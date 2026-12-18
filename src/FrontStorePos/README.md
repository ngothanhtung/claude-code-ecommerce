# VibeCommerce POS (máy bán hàng)

Ứng dụng desktop cho quầy thu ngân: Tauri 2 (Rust) + React 19 + Vite + TypeScript, shadcn/ui (`base-nova`), Tailwind 4, TanStack Query, zustand, Dexie (IndexedDB). Ứng dụng chỉ nói chuyện với host `FrontStorePosApi` (`/pos/v1`); hướng dẫn cài đặt và vận hành nằm ở mục "Máy bán hàng (POS)" của `RUN.md`.

## Chạy khi phát triển

Cần Node 22+, Rust (stable) và các gói hệ thống của Tauri (macOS: Xcode Command Line Tools; Windows: WebView2 + MSVC build tools; Linux: `libwebkit2gtk-4.1-dev`, `libssl-dev`, …).

```bash
dotnet run --project src/FrontStorePosApi/VibeCommerce.FrontStorePosApi   # https://localhost:7400
cd src/FrontStorePos
npm install
npm run tauri dev
```

Lần đầu app hỏi địa chỉ máy chủ (`https://localhost:7400`) và mã ghép: tạo máy ở trang quản trị "Bán hàng > Bán tại quầy > Máy bán hàng", bấm "Tạo mã ghép". Thu ngân là tài khoản nhân sự có quyền `pos.sell`.

## Kiểm tra

```bash
npm test            # vitest (giỏ, lệnh bán chờ, máy quét, raster, …)
npm run typecheck
npm run lint        # oxlint
npm run check:i18n  # mọi chuỗi t("…") có bản tiếng Anh trong src/locales/en.json
npm run build       # bản web trong dist/ (Tauri nạp khi build)
cd src-tauri && cargo test && cargo clippy
cd src-tauri/plugins/printer && cargo test
```

## Cấu trúc

- `src/screens/`: màn hình ghép máy, đăng nhập, mở ca, bán hàng, màn hình khách (`?view=customer`).
- `src/lib/`:
  - `api.ts`, `native.ts`: mọi request đi qua lệnh Rust `pos_request`. CSP của bản build là `connect-src ipc:`, nên webview không tự gọi HTTP.
  - `session.ts`: token thu ngân trong `sessionStorage`, tự làm mới trước khi hết hạn.
  - `catalog.ts`, `db.ts`, `lookup.ts`: danh mục trong IndexedDB, đồng bộ theo `since` mỗi 5 phút.
  - `cart.ts`, `quote.ts`, `sale.ts`: giỏ được lưu lại, lệnh bán chờ được gửi lại cùng `clientSaleId` khi có mạng lại.
  - `network.ts`: ping `health` mỗi 10 giây.
  - `scanner.ts`: phát hiện máy quét (≥ 6 ký tự, < 35 ms mỗi phím, Enter).
  - `raster.ts`, `receipt-layout.ts`, `printer-native.ts`: dựng hoá đơn bằng canvas rồi in raster 1-bit.
  - `customer-display.ts`: cửa sổ màn hình khách.
  - `updates.ts`: kiểm cập nhật.
- `src-tauri/src/`: `api.rs` (`pos_request`, `pos_image`), `device.rs` (ghép máy, khoá thiết bị trong keychain/Credential Manager/Secret Service), `server.rs` (chuẩn hoá địa chỉ máy chủ, chỉ cho đường dẫn `/pos/v1/` và `/user-content/`).
- `src-tauri/plugins/printer/`: plugin `tauri-plugin-vibe-printer`, gồm lệnh ESC/POS (`GS v 0`, cắt giấy, `ESC p` mở két) và đường truyền TCP 9100 hoặc hàng in hệ điều hành ở chế độ RAW (`lp -o raw`; Windows `WritePrinter`).

## Quy ước

- `src/components/ui/*` giữ nguyên như shadcn CLI sinh ra (`npx shadcn add <name> --overwrite`), không sửa tay.
- Chuỗi giao diện là khoá tiếng Việt bọc trong `t()`, bản tiếng Anh ở `src/locales/en.json`. Hoá đơn in ra luôn bằng tiếng Việt.
- Lệnh Rust mới phải khai báo trong `src-tauri/build.rs` và cấp cho cửa sổ `main` trong `capabilities/default.json`. Cửa sổ `customer` chỉ có quyền sự kiện.

## Phát hành

Workflow `.github/workflows/pos-release.yml` chạy khi đẩy tag `pos-v<phiên bản>` và build cho Windows, macOS (arm64, x64) và Linux. Bản build ở máy dev không tạo gói updater (`createUpdaterArtifacts: false`). Trên CI, updater chỉ bật khi repo có secret khoá ký `TAURI_SIGNING_PRIVATE_KEY` và hai biến `POS_UPDATER_PUBKEY`, `POS_UPDATER_ENDPOINT`. Job `feed` gom `latest.json` và các gói vào artifact `releases/`, chép lên `/opt/vibecommerce/releases` của VPS để Caddy phục vụ ở `https://pos.<tên miền>/releases/`.
