mod api;
mod device;
mod server;

use tauri::Manager;

#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
    tauri::Builder::default()
        .plugin(tauri_plugin_opener::init())
        .plugin(tauri_plugin_store::Builder::new().build())
        .plugin(tauri_plugin_vibe_printer::init())
        // The customer window is placed on the monitor picked in the settings each time, not where it last was.
        .plugin(tauri_plugin_window_state::Builder::new().with_denylist(&["customer"]).build())
        .plugin(tauri_plugin_updater::Builder::new().build())
        .plugin(tauri_plugin_process::init())
        .setup(|app| {
            let state = api::ApiState::new(app.handle())?;
            app.manage(state);
            Ok(())
        })
        // Closing the selling window quits, even when the customer display is still open.
        .on_window_event(|window, event| {
            if window.label() == "main" && matches!(event, tauri::WindowEvent::Destroyed) {
                window.app_handle().exit(0);
            }
        })
        .invoke_handler(tauri::generate_handler![api::pos_device, api::pos_pair, api::pos_unpair, api::pos_request, api::pos_image])
        .run(tauri::generate_context!())
        .expect("error while running tauri application");
}
