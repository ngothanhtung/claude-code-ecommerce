//! Addresses of the POS server: what a cashier may pair with, and which URLs a request may reach.

use url::Url;

/// API prefix of the POS host; requests from the webview may only reach paths under it.
pub const API_PREFIX: &str = "/pos/v1/";

/// Turns what was typed on the pairing screen into the server origin (`https://pos.example.vn`).
///
/// Only `https` is accepted, except `http` to this computer (`localhost`, `127.0.0.1`, `::1`) for development.
/// A path, query, fragment or user info is refused: the origin is all the app keeps.
pub fn normalize_server_url(input: &str) -> Result<Url, String> {
    let text = input.trim();
    if text.is_empty() {
        return Err("Nhập địa chỉ máy chủ.".into());
    }
    let with_scheme = if text.contains("://") { text.to_string() } else { format!("https://{text}") };
    let url = Url::parse(&with_scheme).map_err(|_| "Địa chỉ máy chủ không hợp lệ.".to_string())?;

    let host = url.host_str().ok_or_else(|| "Địa chỉ máy chủ không hợp lệ.".to_string())?;
    match url.scheme() {
        "https" => {}
        "http" if is_loopback(host) => {}
        "http" => return Err("Máy chủ phải dùng https (http chỉ dùng cho localhost).".into()),
        _ => return Err("Địa chỉ máy chủ phải bắt đầu bằng https://.".into()),
    }
    if !url.username().is_empty() || url.password().is_some() {
        return Err("Địa chỉ máy chủ không được chứa tên đăng nhập.".into());
    }
    if url.path() != "/" || url.query().is_some() || url.fragment().is_some() {
        return Err("Chỉ nhập địa chỉ máy chủ, không kèm đường dẫn.".into());
    }
    Ok(url)
}

fn is_loopback(host: &str) -> bool {
    matches!(host, "localhost" | "127.0.0.1" | "[::1]" | "::1")
}

/// Media files (receipt logo) served by every host under this prefix.
pub const MEDIA_PREFIX: &str = "/user-content/";

/// The URL of an API path on the paired server. The path must start with `/pos/v1/` and stay on that server.
pub fn api_url(server: &Url, path_and_query: &str) -> Result<Url, String> {
    url_under(server, path_and_query, API_PREFIX, true).ok_or_else(|| format!("Đường dẫn API không hợp lệ: {path_and_query}"))
}

/// The URL of a media file (`/user-content/<name>`) on the paired server; no query.
pub fn media_url(server: &Url, path: &str) -> Result<Url, String> {
    url_under(server, path, MEDIA_PREFIX, false).ok_or_else(|| format!("Đường dẫn ảnh không hợp lệ: {path}"))
}

fn url_under(server: &Url, path: &str, prefix: &str, query: bool) -> Option<Url> {
    if !path.starts_with(prefix)
        || path.contains('\\')
        || path.contains('#')
        || (!query && path.contains('?'))
        || path.chars().any(|c| c.is_control() || c == ' ')
    {
        return None;
    }
    let url = server.join(path).ok()?;
    // join() resolves "..": what comes out must still be the same origin under the prefix.
    (url.origin() == server.origin() && url.path().starts_with(prefix)).then_some(url)
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn https_origin_is_kept() {
        assert_eq!(normalize_server_url("https://pos.example.vn").unwrap().as_str(), "https://pos.example.vn/");
        assert_eq!(normalize_server_url("  https://pos.example.vn/ ").unwrap().as_str(), "https://pos.example.vn/");
        assert_eq!(normalize_server_url("https://pos.example.vn:8443").unwrap().as_str(), "https://pos.example.vn:8443/");
    }

    #[test]
    fn missing_scheme_means_https() {
        assert_eq!(normalize_server_url("pos.example.vn").unwrap().as_str(), "https://pos.example.vn/");
    }

    #[test]
    fn http_only_on_this_computer() {
        assert!(normalize_server_url("http://localhost:5400").is_ok());
        assert!(normalize_server_url("http://127.0.0.1:5400").is_ok());
        assert!(normalize_server_url("http://[::1]:5400").is_ok());
        assert!(normalize_server_url("http://pos.example.vn").is_err());
        assert!(normalize_server_url("http://192.168.1.10:5400").is_err());
        assert!(normalize_server_url("http://localhost.evil.com").is_err());
    }

    #[test]
    fn other_schemes_paths_and_credentials_are_refused() {
        for bad in [
            "",
            "ftp://pos.example.vn",
            "file:///etc/passwd",
            "javascript:alert(1)",
            "https://pos.example.vn/pos/v1",
            "https://pos.example.vn/?x=1",
            "https://pos.example.vn/#x",
            "https://user:pass@pos.example.vn",
            "https://",
        ] {
            assert!(normalize_server_url(bad).is_err(), "{bad} should be refused");
        }
    }

    #[test]
    fn api_paths_stay_on_the_server() {
        let server = normalize_server_url("https://pos.example.vn").unwrap();
        assert_eq!(api_url(&server, "/pos/v1/health").unwrap().as_str(), "https://pos.example.vn/pos/v1/health");
        assert_eq!(
            api_url(&server, "/pos/v1/products/lookup?code=893%201").unwrap().as_str(),
            "https://pos.example.vn/pos/v1/products/lookup?code=893%201"
        );
        for bad in [
            "https://evil.com/pos/v1/health",
            "//evil.com/pos/v1/health",
            "/pos/v1/../../api/orders",
            "/pos/v1/%2e%2e/api",
            "/api/orders",
            "/pos/v2/health",
            "pos/v1/health",
            "/pos/v1/health#x",
            "/pos/v1/a b",
            "/pos/v1/\\evil.com",
        ] {
            assert!(api_url(&server, bad).is_err(), "{bad} should be refused");
        }
    }

    #[test]
    fn media_urls_stay_under_user_content() {
        let server = Url::parse("https://pos.example.vn/").unwrap();
        assert_eq!(media_url(&server, "/user-content/logo%20shop.png").unwrap().as_str(), "https://pos.example.vn/user-content/logo%20shop.png");
        for bad in ["/pos/v1/x", "/user-content/../pos/v1/auth/me", "/user-content/a.png?x=1", "//evil.com/user-content/a.png", "/user-content/%2e%2e/secret", "/user-content/a\\b"] {
            assert!(media_url(&server, bad).is_err(), "{bad}");
        }
    }
}
