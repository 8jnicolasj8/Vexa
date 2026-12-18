// Modified for Vexa (2026-12-18).
// Snapshots sent to the frontend. They never include the token.
use serde::{Deserialize, Serialize};

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct VexaContext {
    #[serde(rename = "boardId", default)]
    pub board_id: String,
    #[serde(rename = "modeId", default)]
    pub mode_id: String,
    #[serde(default)]
    pub process: String,
    #[serde(default)]
    pub reason: String,
    #[serde(default)]
    pub pinned: bool,
    #[serde(default)]
    pub accent: String,
    #[serde(rename = "boardName", default)]
    pub board_name: String,
    #[serde(rename = "modeName", default)]
    pub mode_name: String,
    #[serde(rename = "taskbarApps", default)]
    pub taskbar_apps: Vec<String>,
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct AgentEvent {
    #[serde(default)]
    pub tool: String,
    #[serde(default)]
    pub status: String,
    #[serde(default)]
    pub title: String,
    #[serde(default)]
    pub message: String,
    #[serde(default)]
    pub estimated: bool,
    #[serde(default)]
    pub at: String,
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct VexaState {
    pub connection: String,
    pub enabled: bool,
    pub version: String,
    pub context: Option<VexaContext>,
    pub agents: Vec<AgentEvent>,
    pub calendar: Option<serde_json::Value>,
    pub alert: Option<serde_json::Value>,
}

impl VexaState {
    pub const fn new() -> Self {
        Self {
            connection: String::new(),
            enabled: false,
            version: String::new(),
            context: None,
            agents: Vec::new(),
            calendar: None,
            alert: None,
        }
    }
}

impl Default for VexaState {
    fn default() -> Self {
        Self::new()
    }
}
