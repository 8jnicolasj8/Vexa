// Modified for Vexa (2026-12-18).
// Vexa Studio connector: WebSocket client, token handling and state snapshots.
pub mod client;
pub mod token;
pub mod types;

use std::sync::mpsc::Sender;
use std::sync::{Mutex, OnceLock};
use tauri::{AppHandle, Emitter};

use crate::vexa::types::{VexaContext, VexaState};

pub static VEXA_STATE: Mutex<VexaState> = Mutex::new(VexaState::new());
pub static VEXA_TX: OnceLock<Sender<String>> = OnceLock::new();

pub fn get_state() -> VexaState {
    VEXA_STATE
        .lock()
        .map(|guard| guard.clone())
        .unwrap_or_else(|_| VexaState::new())
}

pub fn emit_state(app: &AppHandle) {
    let state = get_state();
    let _ = app.emit("vexa-state", state);
}

pub fn emit_context(app: &AppHandle, context: &VexaContext) {
    let _ = app.emit("vexa-context", context);
}

pub fn emit_agent(app: &AppHandle, evt: &types::AgentEvent) {
    let _ = app.emit("vexa-agent-event", evt);
}

pub fn emit_calendar(app: &AppHandle, calendar: &serde_json::Value) {
    let _ = app.emit("vexa-calendar", calendar);
}

pub fn emit_alert(app: &AppHandle, alert: &serde_json::Value) {
    let _ = app.emit("vexa-alert", alert);
}

/// Queue a command for the connector thread. Returns false when not connected.
pub fn send_command(json: String) -> bool {
    match VEXA_TX.get() {
        Some(tx) => tx.send(json).is_ok(),
        None => false,
    }
}

pub fn start(app: AppHandle) {
    std::thread::Builder::new()
        .name("vexa-connector".into())
        .spawn(move || client::run(app))
        .ok();
}

// --- IPC commands (registered in main.rs) ---

#[tauri::command]
pub fn vexa_get_state() -> VexaState {
    get_state()
}

#[tauri::command]
pub async fn vexa_calendar_add(title: String, start: String, duration_min: u32) -> bool {
    let command = serde_json::json!({
        "v": 1,
        "id": format!("cal-{}", crate::utils::get_now_ms()),
        "t": "calendar.add",
        "d": { "title": title, "start": start, "durationMin": duration_min }
    });
    send_command(command.to_string())
}

#[tauri::command]
pub async fn vexa_pomodoro_event(phase: String, minutes: u32) {
    let command = serde_json::json!({
        "v": 1,
        "t": "pomodoro.event",
        "d": { "phase": phase, "minutes": minutes }
    });
    send_command(command.to_string());
}

#[tauri::command]
pub fn vexa_confirm_alert(alert_id: String) {
    if let Ok(mut guard) = VEXA_STATE.lock() {
        let matches = guard
            .alert
            .as_ref()
            .and_then(|a| a.get("alertId"))
            .and_then(|v| v.as_str())
            == Some(alert_id.as_str());
        if matches {
            guard.alert = None;
        }
    }
}
