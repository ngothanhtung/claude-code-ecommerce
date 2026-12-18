fn main() {
    // Declaring the app's own commands lets capabilities decide which window may call them
    // (the customer display window gets none of them).
    tauri_build::try_build(
        tauri_build::Attributes::new()
            .app_manifest(tauri_build::AppManifest::new().commands(&["pos_device", "pos_pair", "pos_unpair", "pos_request", "pos_image"])),
    )
    .expect("failed to run tauri-build");
}
