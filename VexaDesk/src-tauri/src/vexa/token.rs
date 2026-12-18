// Modified for Vexa (2026-12-18).
// Desktop token for Vexa Studio. Never sent to the frontend or logged.
// Order: VEXA_DESK_TOKEN env (set by the Core when it launches VexaDesk),
// then desk.token in the Core data dir (DPAPI, current user).
use base64::engine::general_purpose::URL_SAFE_NO_PAD;
use base64::Engine as _;
use std::path::PathBuf;
use windows::Win32::Foundation::{LocalFree, HLOCAL};
use windows::Win32::Security::Cryptography::{CryptUnprotectData, CRYPT_INTEGER_BLOB};

fn data_dir() -> PathBuf {
    let args: Vec<String> = std::env::args().collect();
    for i in 0..args.len() {
        if args[i] == "--data-dir" && i + 1 < args.len() {
            return PathBuf::from(&args[i + 1]);
        }
        if let Some(value) = args[i].strip_prefix("--data-dir=") {
            return PathBuf::from(value);
        }
    }
    if let Ok(dir) = std::env::var("VEXA_DATA_DIR") {
        if !dir.trim().is_empty() {
            return PathBuf::from(dir);
        }
    }
    if let Ok(dir) = std::env::var("VEXA_DESK_DATA_DIR") {
        if !dir.trim().is_empty() {
            return PathBuf::from(dir);
        }
    }
    let appdata = std::env::var("APPDATA").unwrap_or_default();
    PathBuf::from(appdata).join("Vexa")
}

fn unprotect(protected_b64: &str) -> Option<String> {
    let input = URL_SAFE_NO_PAD
        .decode(protected_b64.trim())
        .or_else(|_| base64::engine::general_purpose::STANDARD.decode(protected_b64.trim()))
        .ok()?;
    if input.is_empty() {
        return None;
    }
    unsafe {
        let in_blob = CRYPT_INTEGER_BLOB {
            cbData: input.len() as u32,
            pbData: input.as_ptr() as *mut u8,
        };
        let mut out_blob = CRYPT_INTEGER_BLOB::default();
        CryptUnprotectData(
            &in_blob,
            None,
            None,
            None,
            None,
            1, // CRYPTPROTECT_UI_FORBIDDEN
            &mut out_blob,
        )
        .ok()?;
        let bytes = std::slice::from_raw_parts(out_blob.pbData, out_blob.cbData as usize).to_vec();
        let _ = LocalFree(Some(HLOCAL(out_blob.pbData as *mut _)));
        let text = String::from_utf8(bytes).ok()?;
        let trimmed = text.trim().to_string();
        if trimmed.is_empty() {
            None
        } else {
            Some(trimmed)
        }
    }
}

pub fn resolve_token() -> Option<String> {
    if let Ok(value) = std::env::var("VEXA_DESK_TOKEN") {
        if !value.trim().is_empty() {
            return Some(value.trim().to_string());
        }
    }
    let path = data_dir().join("desk.token");
    let content = std::fs::read_to_string(path).ok()?;
    unprotect(&content)
}

pub fn core_data_dir() -> PathBuf {
    data_dir()
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn rejects_empty_or_garbage_token() {
        assert!(unprotect("").is_none());
        assert!(unprotect("not-a-valid-token").is_none());
    }
}
