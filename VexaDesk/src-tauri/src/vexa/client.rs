// Modified for Vexa (2026-12-18).
// Blocking WebSocket client to the local Core (ws://127.0.0.1:47802/desk).
// Reconnects with exponential backoff. Only 127.0.0.1 is ever contacted.
use std::sync::mpsc;
use std::time::Duration;

use serde_json::{json, Value};
use tauri::AppHandle;

use crate::vexa::token;
use crate::vexa::types::{AgentEvent, VexaContext};
use crate::vexa::{
    emit_agent, emit_alert, emit_calendar, emit_context, emit_state, VEXA_STATE, VEXA_TX,
};

const CORE_WS: &str = "ws://127.0.0.1:47802/desk";
const MAX_AGENTS: usize = 30;

fn set_connection(connection: &str, enabled: bool) {
    if let Ok(mut guard) = VEXA_STATE.lock() {
        guard.connection = connection.to_string();
        guard.enabled = enabled;
    }
}

fn handle_message(app: &AppHandle, text: &str) {
    let Ok(root) = serde_json::from_str::<Value>(text) else {
        return;
    };
    let kind = root.get("t").and_then(|v| v.as_str()).unwrap_or("");
    let data = root.get("d").cloned().unwrap_or(Value::Null);
    match kind {
        "context.changed" => {
            if let Ok(context) = serde_json::from_value::<VexaContext>(data) {
                if let Ok(mut guard) = VEXA_STATE.lock() {
                    guard.context = Some(context.clone());
                    guard.connection = "connected".into();
                    guard.enabled = true;
                }
                emit_context(app, &context);
            }
        }
        "agent.event" => {
            if let Ok(evt) = serde_json::from_value::<AgentEvent>(data) {
                if let Ok(mut guard) = VEXA_STATE.lock() {
                    let duplicate = guard
                        .agents
                        .iter()
                        .any(|a| a.at == evt.at && a.tool == evt.tool && a.message == evt.message);
                    if !duplicate {
                        guard.agents.insert(0, evt.clone());
                        guard.agents.truncate(MAX_AGENTS);
                    }
                }
                emit_agent(app, &evt);
            }
        }
        "calendar.state" => {
            if let Ok(mut guard) = VEXA_STATE.lock() {
                guard.calendar = Some(data.clone());
            }
            emit_calendar(app, &data);
        }
        "alert" => {
            if let Ok(mut guard) = VEXA_STATE.lock() {
                guard.alert = Some(data.clone());
            }
            emit_alert(app, &data);
        }
        "state.update" => {
            if let Some(key) = data.get("key").and_then(|v| v.as_str()) {
                if key == "bloom-vexa-enabled" {
                    if let Some(value) = data.get("value").and_then(|v| v.as_str()) {
                        if let Ok(mut guard) = VEXA_STATE.lock() {
                            guard.enabled = value == "true";
                        }
                        emit_state(app);
                    }
                }
            }
        }
        _ => {}
    }
}

fn send_text(
    ws: &mut tungstenite::WebSocket<tungstenite::stream::MaybeTlsStream<std::net::TcpStream>>,
    text: &str,
) -> Result<(), Box<dyn std::error::Error + Send + Sync>> {
    ws.send(tungstenite::Message::Text(text.to_string().into()))?;
    ws.flush()?;
    Ok(())
}

fn run_session(
    app: &AppHandle,
    token_value: &str,
    rx: &mpsc::Receiver<String>,
) -> Result<(), Box<dyn std::error::Error + Send + Sync>> {
    let url = format!(
        "{CORE_WS}?token={}",
        urlencoding_encode(token_value)
    );
    let (mut ws, _) = tungstenite::connect(&url)?;
    if let tungstenite::stream::MaybeTlsStream::Plain(stream) = ws.get_mut() {
        let _ = stream.set_read_timeout(Some(Duration::from_millis(200)));
    }
    let hello = json!({
        "v": 1,
        "t": "desk.hello",
        "d": { "version": env!("CARGO_PKG_VERSION"), "caps": ["context", "agents", "calendar", "alerts", "pomodoro"] }
    });
    send_text(&mut ws, &hello.to_string())?;

    if let Ok(mut guard) = VEXA_STATE.lock() {
        guard.connection = "connected".into();
        guard.enabled = true;
        guard.version = env!("CARGO_PKG_VERSION").to_string();
    }
    emit_state(app);

    loop {
        while let Ok(command) = rx.try_recv() {
            if send_text(&mut ws, &command).is_err() {
                return Ok(());
            }
        }
        match ws.read() {
            Ok(tungstenite::Message::Text(text)) => handle_message(app, text.as_str()),
            Ok(tungstenite::Message::Binary(bytes)) => {
                if let Ok(text) = String::from_utf8(bytes.to_vec()) {
                    handle_message(app, &text);
                }
            }
            Ok(tungstenite::Message::Close(_)) => return Ok(()),
            Ok(_) => {}
            Err(tungstenite::Error::Io(err))
                if matches!(
                    err.kind(),
                    std::io::ErrorKind::WouldBlock | std::io::ErrorKind::TimedOut
                ) => {}
            Err(err) => return Err(err.into()),
        }
    }
}

fn urlencoding_encode(value: &str) -> String {
    let mut out = String::with_capacity(value.len());
    for byte in value.bytes() {
        match byte {
            b'A'..=b'Z' | b'a'..=b'z' | b'0'..=b'9' | b'-' | b'_' | b'.' | b'~' => {
                out.push(byte as char)
            }
            _ => out.push_str(&format!("%{byte:02X}")),
        }
    }
    out
}

pub fn run(app: AppHandle) {
    let (tx, rx) = mpsc::channel::<String>();
    let _ = VEXA_TX.set(tx);

    let Some(token_value) = token::resolve_token() else {
        if let Ok(mut guard) = VEXA_STATE.lock() {
            guard.connection = "unavailable".into();
            guard.enabled = false;
        }
        emit_state(&app);
        // No token: behave like Bloom. Keep draining commands without errors.
        while rx.recv_timeout(Duration::from_secs(60)).is_ok() {}
        return;
    };

    let mut backoff = Duration::from_secs(1);
    loop {
        set_connection("connecting", true);
        emit_state(&app);
        let result = run_session(&app, &token_value, &rx);
        if let Ok(mut guard) = VEXA_STATE.lock() {
            guard.connection = if token::resolve_token().is_some() {
                "connecting".into()
            } else {
                "unavailable".into()
            };
        }
        emit_state(&app);
        match result {
            Ok(()) => backoff = Duration::from_secs(1),
            Err(_) => {
                backoff = (backoff * 2).min(Duration::from_secs(30));
            }
        }
        std::thread::sleep(backoff.min(Duration::from_secs(5)));
    }
}
