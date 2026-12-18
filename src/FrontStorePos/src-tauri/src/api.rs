//! HTTP to the paired POS server, made in Rust so the device secret never reaches the webview.
//!
//! `pos_request` only takes a path under `/pos/v1/`; the server is the one saved at pairing and the
//! `X-Pos-Device` header is added here. There is no other way for the webview to make network calls.

use std::{collections::HashMap, path::PathBuf, sync::Mutex, time::Duration};

use reqwest::{header::HeaderMap, Method};
use serde::{Deserialize, Serialize};
use tauri::{AppHandle, Manager, State};
use url::Url;

use crate::{
    device::{self, Pairing, PairedRegister},
    server,
};

const DEVICE_HEADER: &str = "X-Pos-Device";
const DEFAULT_TIMEOUT_MS: u64 = 30_000;
const MAX_TIMEOUT_MS: u64 = 120_000;
/// Headers a script may set; anything else (Host, Cookie, X-Pos-Device…) is refused.
const ALLOWED_HEADERS: [&str; 5] = ["authorization", "content-type", "accept", "accept-language", "x-request-id"];

pub struct ApiState {
    client: reqwest::Client,
    config_dir: PathBuf,
    pairing: Mutex<Option<Pairing>>,
    /// Read from the credential store once: on macOS every read of an unsigned build may ask the user.
    secret: Mutex<Option<String>>,
}

impl ApiState {
    pub fn new(app: &AppHandle) -> Result<Self, String> {
        let config_dir = app.path().app_config_dir().map_err(|e| e.to_string())?;
        let client = reqwest::Client::builder()
            .user_agent(concat!("VibeCommercePos/", env!("CARGO_PKG_VERSION")))
            .connect_timeout(Duration::from_secs(10))
            .redirect(reqwest::redirect::Policy::none())
            .build()
            .map_err(|e| e.to_string())?;
        let pairing = device::read_pairing(&config_dir);
        Ok(Self { client, config_dir, pairing: Mutex::new(pairing), secret: Mutex::new(None) })
    }

    fn device_header(&self) -> Result<(Pairing, String), ApiError> {
        let pairing = self.pairing.lock().unwrap().clone().ok_or_else(ApiError::not_paired)?;
        let mut cached = self.secret.lock().unwrap();
        if cached.is_none() {
            *cached = device::device_secret_get().map_err(ApiError::device)?;
        }
        let secret = cached.clone().ok_or_else(ApiError::not_paired)?;
        let value = format!("{}.{}", pairing.device_id, secret);
        Ok((pairing, value))
    }
}

/// A failure before an HTTP answer arrived. HTTP errors (4xx/5xx) are normal responses.
#[derive(Debug, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct ApiError {
    /// `not-paired`, `invalid-request`, `timeout`, `network`, `device`.
    kind: &'static str,
    message: String,
}

impl ApiError {
    fn not_paired() -> Self {
        Self { kind: "not-paired", message: "Máy chưa được ghép với quầy.".into() }
    }
    fn invalid(message: impl Into<String>) -> Self {
        Self { kind: "invalid-request", message: message.into() }
    }
    fn device(message: String) -> Self {
        Self { kind: "device", message }
    }
    fn from_reqwest(e: reqwest::Error) -> Self {
        if e.is_timeout() {
            Self { kind: "timeout", message: "Máy chủ không trả lời kịp.".into() }
        } else {
            Self { kind: "network", message: format!("Không kết nối được máy chủ: {}", root_cause(&e)) }
        }
    }
}

fn root_cause(e: &(dyn std::error::Error + 'static)) -> String {
    let mut current = e;
    while let Some(source) = current.source() {
        current = source;
    }
    current.to_string()
}

#[derive(Debug, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct ApiRequest {
    method: String,
    path: String,
    #[serde(default)]
    headers: HashMap<String, String>,
    body: Option<String>,
    timeout_ms: Option<u64>,
}

#[derive(Debug, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct ApiResponse {
    status: u16,
    content_type: Option<String>,
    retry_after: Option<String>,
    body: String,
}

async fn send(client: &reqwest::Client, method: Method, url: Url, headers: HeaderMap, body: Option<String>, timeout_ms: u64) -> Result<ApiResponse, ApiError> {
    let mut request = client.request(method, url).headers(headers).timeout(Duration::from_millis(timeout_ms));
    if let Some(body) = body {
        request = request.body(body);
    }
    let response = request.send().await.map_err(ApiError::from_reqwest)?;
    let status = response.status().as_u16();
    let header = |name: &str| response.headers().get(name).and_then(|v| v.to_str().ok()).map(str::to_string);
    let content_type = header("content-type");
    let retry_after = header("retry-after");
    let body = response.text().await.map_err(ApiError::from_reqwest)?;
    Ok(ApiResponse { status, content_type, retry_after, body })
}

fn build_headers(extra: &HashMap<String, String>) -> Result<HeaderMap, ApiError> {
    let mut headers = HeaderMap::new();
    for (name, value) in extra {
        let lower = name.to_ascii_lowercase();
        if !ALLOWED_HEADERS.contains(&lower.as_str()) {
            return Err(ApiError::invalid(format!("Header không được phép: {name}")));
        }
        let name = reqwest::header::HeaderName::from_bytes(lower.as_bytes()).map_err(|_| ApiError::invalid("Header không hợp lệ."))?;
        let value = reqwest::header::HeaderValue::from_str(value).map_err(|_| ApiError::invalid("Header không hợp lệ."))?;
        headers.insert(name, value);
    }
    Ok(headers)
}

fn parse_method(method: &str) -> Result<Method, ApiError> {
    match method.to_ascii_uppercase().as_str() {
        "GET" => Ok(Method::GET),
        "POST" => Ok(Method::POST),
        "PUT" => Ok(Method::PUT),
        "DELETE" => Ok(Method::DELETE),
        "PATCH" => Ok(Method::PATCH),
        _ => Err(ApiError::invalid(format!("Phương thức không được phép: {method}"))),
    }
}

/// The current pairing (server, device, register), or null when this computer is not paired.
#[tauri::command]
pub fn pos_device(state: State<'_, ApiState>) -> Option<Pairing> {
    state.pairing.lock().unwrap().clone()
}

#[derive(Debug, Deserialize)]
#[serde(rename_all = "camelCase")]
struct PairResponse {
    device_id: i64,
    secret: String,
    register: PairedRegister,
}

/// Pairs with a register using the code shown in the back office. On success (200) the body is the new
/// [`Pairing`] (the secret goes to the credential store); any other answer is returned as is.
#[tauri::command]
pub async fn pos_pair(state: State<'_, ApiState>, server: String, code: String, device_name: String) -> Result<ApiResponse, ApiError> {
    let server = server::normalize_server_url(&server).map_err(ApiError::invalid)?;
    let url = server::api_url(&server, "/pos/v1/devices/pair").map_err(ApiError::invalid)?;
    let body = serde_json::json!({ "code": code, "deviceName": device_name }).to_string();
    let mut headers = HeaderMap::new();
    headers.insert(reqwest::header::CONTENT_TYPE, "application/json".parse().unwrap());
    let mut response = send(&state.client, Method::POST, url, headers, Some(body), DEFAULT_TIMEOUT_MS).await?;
    if response.status != 200 {
        return Ok(response);
    }

    let paired: PairResponse = serde_json::from_str(&response.body).map_err(|_| ApiError::invalid("Máy chủ trả lời không đúng định dạng."))?;
    device::device_secret_set(&paired.secret).map_err(ApiError::device)?;
    let pairing = Pairing { server: server.to_string(), device_id: paired.device_id, device_name: device_name.trim().to_string(), register: paired.register };
    device::write_pairing(&state.config_dir, &pairing).map_err(ApiError::device)?;
    *state.secret.lock().unwrap() = Some(paired.secret);
    *state.pairing.lock().unwrap() = Some(pairing.clone());
    response.body = serde_json::to_string(&pairing).unwrap();
    Ok(response)
}

/// Forgets the pairing (secret and file), e.g. after the server answered `device-not-paired`.
#[tauri::command]
pub fn pos_unpair(state: State<'_, ApiState>) -> Result<(), ApiError> {
    device::device_secret_clear().map_err(ApiError::device)?;
    device::delete_pairing(&state.config_dir).map_err(ApiError::device)?;
    *state.secret.lock().unwrap() = None;
    *state.pairing.lock().unwrap() = None;
    Ok(())
}

/// A request to the paired server. `path` must start with `/pos/v1/` (query string allowed).
#[tauri::command]
pub async fn pos_request(state: State<'_, ApiState>, request: ApiRequest) -> Result<ApiResponse, ApiError> {
    let method = parse_method(&request.method)?;
    let mut headers = build_headers(&request.headers)?;
    let (pairing, device_header) = state.device_header()?;
    let server = Url::parse(&pairing.server).map_err(|_| ApiError::not_paired())?;
    let url = server::api_url(&server, &request.path).map_err(ApiError::invalid)?;
    headers.insert(DEVICE_HEADER, device_header.parse().map_err(|_| ApiError::not_paired())?);
    let timeout = request.timeout_ms.unwrap_or(DEFAULT_TIMEOUT_MS).clamp(1_000, MAX_TIMEOUT_MS);
    send(&state.client, method, url, headers, request.body, timeout).await
}

/// A media file of the paired server (the receipt logo) as base64: the webview's CSP keeps it from loading images
/// from the server itself. Images only, at most 2 MB.
#[derive(Debug, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct MediaFile {
    content_type: String,
    data: String,
}

const MAX_MEDIA_BYTES: usize = 2 * 1024 * 1024;

#[tauri::command]
pub async fn pos_image(state: State<'_, ApiState>, path: String) -> Result<MediaFile, ApiError> {
    use base64::Engine;
    let pairing = state.pairing.lock().unwrap().clone().ok_or_else(ApiError::not_paired)?;
    let server = Url::parse(&pairing.server).map_err(|_| ApiError::not_paired())?;
    let url = server::media_url(&server, &path).map_err(ApiError::invalid)?;
    let response = state.client.get(url).timeout(Duration::from_secs(15)).send().await.map_err(ApiError::from_reqwest)?;
    if !response.status().is_success() {
        return Err(ApiError::invalid(format!("Không tải được ảnh ({}).", response.status().as_u16())));
    }
    let content_type = response
        .headers()
        .get("content-type")
        .and_then(|v| v.to_str().ok())
        .map(|v| v.split(';').next().unwrap_or("").trim().to_ascii_lowercase())
        .unwrap_or_default();
    if !matches!(content_type.as_str(), "image/png" | "image/jpeg" | "image/gif" | "image/webp") {
        return Err(ApiError::invalid("Tệp không phải ảnh PNG, JPEG, GIF hoặc WebP."));
    }
    if response.content_length().is_some_and(|n| n as usize > MAX_MEDIA_BYTES) {
        return Err(ApiError::invalid("Ảnh lớn hơn 2 MB."));
    }
    let bytes = response.bytes().await.map_err(ApiError::from_reqwest)?;
    if bytes.len() > MAX_MEDIA_BYTES {
        return Err(ApiError::invalid("Ảnh lớn hơn 2 MB."));
    }
    Ok(MediaFile { content_type, data: base64::engine::general_purpose::STANDARD.encode(&bytes) })
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn only_listed_headers_pass() {
        let ok: HashMap<String, String> = [("Authorization".into(), "Bearer x".into()), ("Content-Type".into(), "application/json".into())].into();
        assert_eq!(build_headers(&ok).unwrap().len(), 2);
        for name in ["X-Pos-Device", "Host", "Cookie", "Origin"] {
            let bad: HashMap<String, String> = [(name.to_string(), "x".to_string())].into();
            assert!(build_headers(&bad).is_err(), "{name} should be refused");
        }
    }

    #[test]
    fn only_rest_methods() {
        assert!(parse_method("get").is_ok());
        assert!(parse_method("CONNECT").is_err());
        assert!(parse_method("TRACE").is_err());
    }
}
