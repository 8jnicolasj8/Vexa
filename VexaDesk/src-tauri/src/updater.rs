// Modified for Vexa (2026-12-18).
// C2: Bloom auto-update and release checks are disabled and emptied.
// VexaDesk makes no calls to github.com or any Bloom server in this version.
// The three commands stay registered so the settings UI does not break.
use serde::Serialize;
use tauri::AppHandle;

#[derive(Clone, Default, Serialize)]
pub struct UpdateCheckResult {
    pub available: bool,
}

pub async fn run_startup_check(_app: AppHandle) {}

#[tauri::command]
pub async fn check_for_updates(_app: AppHandle, _force: bool) -> Result<UpdateCheckResult, String> {
    Ok(UpdateCheckResult { available: false })
}

#[tauri::command]
pub async fn install_update(_app: AppHandle) -> Result<(), String> {
    Err("Las actualizaciones automáticas están desactivadas en esta versión.".to_string())
}

#[tauri::command]
pub fn get_update_state(_app: AppHandle) -> UpdateCheckResult {
    UpdateCheckResult { available: false }
}
