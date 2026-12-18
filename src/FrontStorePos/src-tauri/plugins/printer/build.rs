const COMMANDS: &[&str] = &["list_printers", "print_raster", "open_drawer", "test_print"];

fn main() {
    tauri_plugin::Builder::new(COMMANDS).build();
}
