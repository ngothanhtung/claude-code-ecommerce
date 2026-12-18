//! `tauri-plugin-vibe-printer`: receipts as ESC/POS raster images, cash drawer kick, printer list.
//! The webview renders the receipt to a 1-bit image; this plugin only frames it in ESC/POS and sends it.

use base64::Engine;
use tauri::{
    Runtime,
    plugin::{Builder, TauriPlugin},
};

pub mod escpos;
pub mod transport;

use escpos::DrawerPin;
use transport::{PrinterError, PrinterInfo, Target};

async fn blocking<T: Send + 'static>(work: impl FnOnce() -> Result<T, PrinterError> + Send + 'static) -> Result<T, PrinterError> {
    tauri::async_runtime::spawn_blocking(work)
        .await
        .unwrap_or_else(|e| Err(PrinterError::invalid(format!("print task failed: {e}"))))
}

fn pin(number: Option<u8>) -> Result<Option<DrawerPin>, PrinterError> {
    number.map(DrawerPin::from_number).transpose().map_err(PrinterError::invalid)
}

#[tauri::command]
async fn list_printers() -> Result<Vec<PrinterInfo>, PrinterError> {
    blocking(transport::list_printers).await
}

/// `data` = base64 of the 1-bit rows (`width / 8` bytes each). `drawer` = pin to kick after printing (2 or 5).
#[tauri::command]
async fn print_raster(target: Target, width: u32, height: u32, data: String, cut: bool, drawer: Option<u8>) -> Result<(), PrinterError> {
    let image = base64::engine::general_purpose::STANDARD
        .decode(data.as_bytes())
        .map_err(|e| PrinterError::invalid(format!("image is not base64: {e}")))?;
    let bytes = escpos::job(width, height, &image, cut, pin(drawer)?).map_err(PrinterError::invalid)?;
    blocking(move || transport::send(&target, &bytes)).await
}

#[tauri::command]
async fn open_drawer(target: Target, pin: u8) -> Result<(), PrinterError> {
    let mut bytes = escpos::init();
    bytes.extend(escpos::drawer(DrawerPin::from_number(pin).map_err(PrinterError::invalid)?));
    blocking(move || transport::send(&target, &bytes)).await
}

/// Prints a frame and stripes at the given width (no text: works before fonts or the receipt layout are involved).
#[tauri::command]
async fn test_print(target: Target, width: u32) -> Result<(), PrinterError> {
    let (height, image) = escpos::test_pattern(width).map_err(PrinterError::invalid)?;
    let bytes = escpos::job(width, height, &image, true, None).map_err(PrinterError::invalid)?;
    blocking(move || transport::send(&target, &bytes)).await
}

pub fn init<R: Runtime>() -> TauriPlugin<R> {
    Builder::new("vibe-printer")
        .invoke_handler(tauri::generate_handler![list_printers, print_raster, open_drawer, test_print])
        .build()
}
