//! Getting the bytes to the printer: raw TCP (network printers, port 9100) or the operating system's queue in RAW
//! mode (USB printers installed with their driver).

use serde::{Deserialize, Serialize};
use std::io::Write;
use std::net::{TcpStream, ToSocketAddrs};
use std::time::Duration;

const DEFAULT_PORT: u16 = 9100;
const CONNECT_TIMEOUT: Duration = Duration::from_secs(4);
const WRITE_TIMEOUT: Duration = Duration::from_secs(15);

#[derive(Clone, Debug, Deserialize)]
#[serde(tag = "kind", rename_all = "camelCase")]
pub enum Target {
    Tcp { address: String },
    Queue { name: String },
}

#[derive(Debug, Serialize)]
pub struct PrinterError {
    /// `invalid` (bad settings), `unreachable` (no answer), `failed` (the printer or the queue refused),
    /// `unsupported` (no print system on this computer).
    pub kind: &'static str,
    pub message: String,
}

impl PrinterError {
    pub fn invalid(message: impl Into<String>) -> Self {
        Self { kind: "invalid", message: message.into() }
    }
    fn unreachable(message: impl Into<String>) -> Self {
        Self { kind: "unreachable", message: message.into() }
    }
    fn failed(message: impl Into<String>) -> Self {
        Self { kind: "failed", message: message.into() }
    }
    #[allow(dead_code)]
    fn unsupported(message: impl Into<String>) -> Self {
        Self { kind: "unsupported", message: message.into() }
    }
}

#[derive(Debug, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct PrinterInfo {
    pub name: String,
    pub is_default: bool,
}

pub fn send(target: &Target, bytes: &[u8]) -> Result<(), PrinterError> {
    match target {
        Target::Tcp { address } => send_tcp(address, bytes),
        Target::Queue { name } => {
            check_queue_name(name)?;
            os::send_raw(name, bytes)
        }
    }
}

pub fn list_printers() -> Result<Vec<PrinterInfo>, PrinterError> {
    os::list()
}

/// `host`, `host:port`, `[v6]` or `[v6]:port`; port 9100 when missing.
pub fn parse_address(address: &str) -> Result<(String, u16), PrinterError> {
    let address = address.trim();
    let invalid = || PrinterError::invalid(format!("printer address \"{address}\" is not host or host:port"));
    if address.is_empty() || !address.chars().all(|c| c.is_ascii_alphanumeric() || ".-:[]".contains(c)) {
        return Err(invalid());
    }
    let (host, port) = if let Some(rest) = address.strip_prefix('[') {
        let (host, after) = rest.split_once(']').ok_or_else(invalid)?;
        match after {
            "" => (host, None),
            _ => (host, Some(after.strip_prefix(':').ok_or_else(invalid)?)),
        }
    } else if address.matches(':').count() == 1 {
        let (host, port) = address.split_once(':').unwrap();
        (host, Some(port))
    } else {
        (address, None) // host name, IPv4 or bare IPv6
    };
    if host.is_empty() {
        return Err(invalid());
    }
    let port = match port {
        Some(p) => p.parse::<u16>().ok().filter(|p| *p != 0).ok_or_else(invalid)?,
        None => DEFAULT_PORT,
    };
    Ok((host.to_string(), port))
}

fn send_tcp(address: &str, bytes: &[u8]) -> Result<(), PrinterError> {
    let (host, port) = parse_address(address)?;
    let addrs: Vec<_> = (host.as_str(), port)
        .to_socket_addrs()
        .map_err(|e| PrinterError::unreachable(format!("cannot resolve {host}: {e}")))?
        .collect();
    let mut last = None;
    for addr in addrs {
        match TcpStream::connect_timeout(&addr, CONNECT_TIMEOUT) {
            Ok(mut stream) => {
                stream.set_write_timeout(Some(WRITE_TIMEOUT)).ok();
                stream
                    .write_all(bytes)
                    .and_then(|_| stream.flush())
                    .map_err(|e| PrinterError::failed(format!("sending to {addr} failed: {e}")))?;
                let _ = stream.shutdown(std::net::Shutdown::Write);
                return Ok(());
            }
            Err(e) => last = Some(format!("{addr}: {e}")),
        }
    }
    Err(PrinterError::unreachable(format!("cannot connect to the printer ({})", last.unwrap_or_else(|| host.clone()))))
}

/// Queue names go to `lp -d` / `OpenPrinter`: keep them to what print systems use and never let one look like an option.
pub fn check_queue_name(name: &str) -> Result<(), PrinterError> {
    let ok = !name.is_empty()
        && name.len() <= 200
        && !name.starts_with('-')
        && name.chars().all(|c| c.is_alphanumeric() || " _.-@()#,/\\".contains(c));
    if ok { Ok(()) } else { Err(PrinterError::invalid(format!("\"{name}\" is not a printer name"))) }
}

#[cfg(unix)]
mod os {
    use super::{PrinterError, PrinterInfo};
    use std::io::Write;
    use std::process::{Command, Stdio};

    /// CUPS destinations (`lpstat -e`) and the default one (`lpstat -d`).
    pub fn list() -> Result<Vec<PrinterInfo>, PrinterError> {
        let Ok(out) = Command::new("lpstat").arg("-e").output() else {
            return Ok(vec![]); // no CUPS client: only network printers
        };
        let default = Command::new("lpstat")
            .arg("-d")
            .output()
            .ok()
            .and_then(|o| String::from_utf8(o.stdout).ok())
            .and_then(|s| s.split_once(':').map(|(_, name)| name.trim().to_string()));
        Ok(String::from_utf8_lossy(&out.stdout)
            .lines()
            .map(str::trim)
            .filter(|l| !l.is_empty())
            .map(|name| PrinterInfo { name: name.to_string(), is_default: default.as_deref() == Some(name) })
            .collect())
    }

    pub fn send_raw(name: &str, bytes: &[u8]) -> Result<(), PrinterError> {
        let mut child = Command::new("lp")
            .args(["-d", name, "-o", "raw", "-t", "VibeCommerce POS", "--", "-"])
            .stdin(Stdio::piped())
            .stdout(Stdio::null())
            .stderr(Stdio::piped())
            .spawn()
            .map_err(|e| PrinterError::unsupported(format!("cannot run lp: {e}")))?;
        child
            .stdin
            .take()
            .expect("stdin is piped")
            .write_all(bytes)
            .map_err(|e| PrinterError::failed(format!("sending to lp failed: {e}")))?;
        let out = child.wait_with_output().map_err(|e| PrinterError::failed(format!("lp failed: {e}")))?;
        if out.status.success() {
            Ok(())
        } else {
            Err(PrinterError::failed(String::from_utf8_lossy(&out.stderr).trim().to_string()))
        }
    }
}

#[cfg(windows)]
mod os {
    use super::{PrinterError, PrinterInfo};
    use windows::Win32::Graphics::Printing::{
        ClosePrinter, DOC_INFO_1W, EndDocPrinter, EndPagePrinter, EnumPrintersW, GetDefaultPrinterW, OpenPrinterW,
        PRINTER_ENUM_CONNECTIONS, PRINTER_ENUM_LOCAL, PRINTER_HANDLE, PRINTER_INFO_4W, StartDocPrinterW,
        StartPagePrinter, WritePrinter,
    };
    use windows::core::{HSTRING, PCWSTR, PWSTR};

    fn default_printer() -> Option<String> {
        let mut len = 0u32;
        unsafe {
            let _ = GetDefaultPrinterW(None, &mut len);
            if len == 0 {
                return None;
            }
            let mut buf = vec![0u16; len as usize];
            GetDefaultPrinterW(Some(PWSTR(buf.as_mut_ptr())), &mut len).as_bool().then(|| {
                String::from_utf16_lossy(&buf[..(len as usize).saturating_sub(1)])
            })
        }
    }

    pub fn list() -> Result<Vec<PrinterInfo>, PrinterError> {
        let flags = PRINTER_ENUM_LOCAL | PRINTER_ENUM_CONNECTIONS;
        let (mut needed, mut count) = (0u32, 0u32);
        unsafe {
            let _ = EnumPrintersW(flags, PCWSTR::null(), 4, None, &mut needed, &mut count);
            if needed == 0 {
                return Ok(vec![]);
            }
            let mut buf = vec![0u8; needed as usize];
            EnumPrintersW(flags, PCWSTR::null(), 4, Some(&mut buf), &mut needed, &mut count)
                .map_err(|e| PrinterError::failed(format!("cannot list printers: {e}")))?;
            let default = default_printer();
            let infos = std::slice::from_raw_parts(buf.as_ptr() as *const PRINTER_INFO_4W, count as usize);
            Ok(infos
                .iter()
                .filter_map(|i| i.pPrinterName.to_string().ok())
                .map(|name| PrinterInfo { is_default: default.as_deref() == Some(name.as_str()), name })
                .collect())
        }
    }

    struct Printer(PRINTER_HANDLE);

    impl Drop for Printer {
        fn drop(&mut self) {
            unsafe {
                let _ = ClosePrinter(self.0);
            }
        }
    }

    pub fn send_raw(name: &str, bytes: &[u8]) -> Result<(), PrinterError> {
        let failed = |what: &str, e: windows::core::Error| PrinterError::failed(format!("{what}: {e}"));
        unsafe {
            let mut handle = PRINTER_HANDLE::default();
            OpenPrinterW(&HSTRING::from(name), &mut handle, None).map_err(|e| failed("cannot open the printer", e))?;
            let printer = Printer(handle);
            let doc_name = HSTRING::from("VibeCommerce POS");
            let data_type = HSTRING::from("RAW");
            let info = DOC_INFO_1W {
                pDocName: PWSTR(doc_name.as_ptr() as *mut u16),
                pOutputFile: PWSTR::null(),
                pDatatype: PWSTR(data_type.as_ptr() as *mut u16),
            };
            if StartDocPrinterW(printer.0, 1, &info) == 0 {
                return Err(failed("cannot start the print job", windows::core::Error::from_thread()));
            }
            let result = (|| {
                if !StartPagePrinter(printer.0).as_bool() {
                    return Err(failed("cannot start the page", windows::core::Error::from_thread()));
                }
                let mut written = 0u32;
                let ok = WritePrinter(printer.0, bytes.as_ptr() as *const _, bytes.len() as u32, &mut written).as_bool();
                let _ = EndPagePrinter(printer.0);
                if !ok || written as usize != bytes.len() {
                    return Err(failed("sending to the printer failed", windows::core::Error::from_thread()));
                }
                Ok(())
            })();
            let _ = EndDocPrinter(printer.0);
            result
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn addresses_default_to_port_9100() {
        assert_eq!(parse_address("192.168.1.50").unwrap(), ("192.168.1.50".into(), 9100));
        assert_eq!(parse_address(" printer.local:9101 ").unwrap(), ("printer.local".into(), 9101));
        assert_eq!(parse_address("[fe80::1]:9100").unwrap(), ("fe80::1".into(), 9100));
        assert_eq!(parse_address("[::1]").unwrap(), ("::1".into(), 9100));
        assert_eq!(parse_address("fe80::1").unwrap(), ("fe80::1".into(), 9100));
    }

    #[test]
    fn bad_addresses_are_refused() {
        for bad in ["", "http://x", "a b", "host:0", "host:99999", ":9100", "[::1", "[::1]x", "host/path"] {
            assert!(parse_address(bad).is_err(), "{bad}");
        }
    }

    #[test]
    fn queue_names_never_look_like_options() {
        assert!(check_queue_name("XP-80C").is_ok());
        assert!(check_queue_name("EPSON TM-T82 Receipt").is_ok());
        assert!(check_queue_name("\\\\server\\Kitchen").is_ok());
        assert!(check_queue_name("-o").is_err());
        assert!(check_queue_name("").is_err());
        assert!(check_queue_name("a;rm").is_err());
    }

    #[test]
    fn tcp_sends_every_byte_then_closes() {
        use std::io::Read;
        let listener = std::net::TcpListener::bind("127.0.0.1:0").unwrap();
        let port = listener.local_addr().unwrap().port();
        let reader = std::thread::spawn(move || {
            let (mut socket, _) = listener.accept().unwrap();
            let mut got = vec![];
            socket.read_to_end(&mut got).unwrap();
            got
        });
        let bytes: Vec<u8> = (0..50_000u32).map(|i| (i % 251) as u8).collect();
        send(&Target::Tcp { address: format!("127.0.0.1:{port}") }, &bytes).unwrap();
        assert_eq!(reader.join().unwrap(), bytes);
    }

    #[test]
    fn a_closed_port_is_unreachable() {
        let port = std::net::TcpListener::bind("127.0.0.1:0").unwrap().local_addr().unwrap().port();
        let err = send(&Target::Tcp { address: format!("127.0.0.1:{port}") }, b"x").unwrap_err();
        assert_eq!(err.kind, "unreachable");
    }
}
