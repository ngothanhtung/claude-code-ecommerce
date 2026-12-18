//! The pairing of this computer with a cash register.
//!
//! The device secret lives in the OS credential store (Keychain, Windows Credential Manager, Secret Service) and is
//! only read by Rust; the webview never sees it. The rest (server, device id, register) is a JSON file in the app's
//! config folder, written only by Rust so a script cannot point the app at another server.

use std::{fs, path::PathBuf};

use serde::{Deserialize, Serialize};

const KEYRING_SERVICE: &str = "vn.vibecommerce.pos";
const KEYRING_USER: &str = "device-secret";
const PAIRING_FILE: &str = "pairing.json";

#[derive(Clone, Debug, Serialize, Deserialize, PartialEq)]
#[serde(rename_all = "camelCase")]
pub struct PairedRegister {
    pub id: i64,
    pub code: String,
    pub name: String,
}

/// What the webview may know about the pairing (no secret).
#[derive(Clone, Debug, Serialize, Deserialize, PartialEq)]
#[serde(rename_all = "camelCase")]
pub struct Pairing {
    pub server: String,
    pub device_id: i64,
    pub device_name: String,
    pub register: PairedRegister,
}

fn entry() -> Result<keyring::Entry, String> {
    keyring::Entry::new(KEYRING_SERVICE, KEYRING_USER).map_err(|e| format!("Không mở được kho khoá của hệ điều hành: {e}"))
}

/// The device secret saved at pairing, if any.
pub fn device_secret_get() -> Result<Option<String>, String> {
    match entry()?.get_password() {
        Ok(secret) => Ok(Some(secret)),
        Err(keyring::Error::NoEntry) => Ok(None),
        Err(e) => Err(format!("Không đọc được khoá thiết bị: {e}")),
    }
}

pub fn device_secret_set(secret: &str) -> Result<(), String> {
    entry()?.set_password(secret).map_err(|e| format!("Không lưu được khoá thiết bị: {e}"))
}

pub fn device_secret_clear() -> Result<(), String> {
    match entry()?.delete_credential() {
        Ok(()) | Err(keyring::Error::NoEntry) => Ok(()),
        Err(e) => Err(format!("Không xoá được khoá thiết bị: {e}")),
    }
}

pub fn pairing_path(config_dir: &std::path::Path) -> PathBuf {
    config_dir.join(PAIRING_FILE)
}

pub fn read_pairing(config_dir: &std::path::Path) -> Option<Pairing> {
    let text = fs::read_to_string(pairing_path(config_dir)).ok()?;
    serde_json::from_str(&text).ok()
}

pub fn write_pairing(config_dir: &std::path::Path, pairing: &Pairing) -> Result<(), String> {
    fs::create_dir_all(config_dir).map_err(|e| e.to_string())?;
    let text = serde_json::to_string_pretty(pairing).map_err(|e| e.to_string())?;
    fs::write(pairing_path(config_dir), text).map_err(|e| format!("Không lưu được thông tin ghép máy: {e}"))
}

pub fn delete_pairing(config_dir: &std::path::Path) -> Result<(), String> {
    match fs::remove_file(pairing_path(config_dir)) {
        Ok(()) => Ok(()),
        Err(e) if e.kind() == std::io::ErrorKind::NotFound => Ok(()),
        Err(e) => Err(e.to_string()),
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn pairing_file_round_trip() {
        let dir = std::env::temp_dir().join(format!("vibe-pos-test-{}", std::process::id()));
        let pairing = Pairing {
            server: "https://pos.example.vn/".into(),
            device_id: 7,
            device_name: "PC-QUAY-1".into(),
            register: PairedRegister { id: 1, code: "Q1".into(), name: "Quầy 1".into() },
        };
        assert_eq!(read_pairing(&dir), None);
        write_pairing(&dir, &pairing).unwrap();
        assert_eq!(read_pairing(&dir), Some(pairing));
        // The file never holds the secret.
        assert!(!fs::read_to_string(pairing_path(&dir)).unwrap().contains("secret"));
        delete_pairing(&dir).unwrap();
        delete_pairing(&dir).unwrap();
        assert_eq!(read_pairing(&dir), None);
        let _ = fs::remove_dir_all(&dir);
    }
}
