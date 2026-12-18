# Hướng dẫn setup, chạy và triển khai VibeCommerce

VibeCommerce là hệ thống thương mại điện tử dạng *modular monolith* viết bằng ASP.NET Core 11 và Entity Framework Core 11 (`net11.0`), dùng **PostgreSQL**, chạy trên **Linux** (macOS/Windows dùng để phát triển).

Ứng dụng gồm các web host dùng chung một database:

| Host | Thư mục | Vai trò | Cổng khi dev |
|---|---|---|---|
| **FrontStoreWeb** | `src/FrontStoreWeb/VibeCommerce.FrontStoreWeb` | Cửa hàng (MVC + Razor, theme Green Store / Fashion Store / Vibe) | https://localhost:7100 |
| **BackOfficeApi** | `src/BackOfficeApi/VibeCommerce.BackOfficeApi` | API JSON cho trang quản trị | https://localhost:7200 |
| **BackOfficeWeb** | `src/BackOfficeWeb` | Frontend React quản trị | http://localhost:5173 |
| **FrontStoreApi** | `src/FrontStoreApi/VibeCommerce.FrontStoreApi` | API cửa hàng dạng headless (`/store/v1`) cho Next.js, app di động… | https://localhost:7300 |
| **FrontStorePosApi** | `src/FrontStorePosApi/VibeCommerce.FrontStorePosApi` | API máy bán hàng tại quầy (`/pos/v1`) cho app desktop POS | https://localhost:7400 |
| **FrontStorePos** | `src/FrontStorePos` | App desktop máy bán hàng (Tauri 2 + React; Windows, macOS, Linux) | cửa sổ app (Vite ở cổng 1420) |

Ngoài ra có **VibeCommerce.Migrations** (`src/Core/VibeCommerce.Migrations`): chương trình console áp migration vào database, chạy trước khi khởi động các host.

Mã nguồn chia theo lớp module (mỗi host nạp module qua `modules.json`):

| Thư mục | Lớp | Nạp bởi |
|---|---|---|
| `src/Core/Modules` | Core: entity, dữ liệu, nghiệp vụ chung | mọi host |
| `src/BackOffice/Modules` | BackOffice: nghiệp vụ trang quản trị (service, view model), không controller | BackOfficeApi |
| `src/BackOfficeApi/Modules` | BackOfficeApi: controller API mỏng cho trang quản trị, gọi service của BackOffice | BackOfficeApi |
| `src/FrontStore/Modules` | FrontStore: nghiệp vụ phía khách mua hàng dùng chung (catalog, tài khoản khách, cổng thanh toán, wishlist, so sánh) | FrontStoreWeb và FrontStoreApi |
| `src/FrontStoreWeb/Modules` | FrontStoreWeb: controller MVC, view, view component | FrontStoreWeb |
| `src/FrontStoreWeb/Themes` | Theme: mỗi theme một project `VibeCommerce.Theme.<Tên>` (view, CSS, JS, ảnh xem trước) | FrontStoreWeb |
| `src/FrontStoreApi/Modules` | FrontStoreApi: controller API headless | FrontStoreApi |
| `src/FrontStorePosApi/Modules` | FrontStorePosApi: controller API máy bán hàng (thiết bị, thu ngân, bán, ca, hoá đơn) | FrontStorePosApi |

---

## 1. Yêu cầu

| Công cụ | Phiên bản | Ghi chú |
|---|---|---|
| .NET SDK | **11.0.x** (≥ 11.0.100) | `global.json` yêu cầu `11.0.100` với `rollForward: latestFeature`. |
| dotnet-ef | 11.x | Chỉ cần khi tạo migration mới. |
| PostgreSQL | 15+ (khuyến nghị 17) | Cần extension `unaccent` (có sẵn trong bản PostgreSQL chuẩn và image Docker `postgres`). |
| Node.js | 22+ | Chỉ cần khi sửa trang quản trị (`BackOfficeWeb`) hoặc CSS/JS của cửa hàng (`src/FrontStoreWeb`). Frontend quản trị được build riêng khi triển khai. |
| Docker | bất kỳ | Cách nhanh nhất để có PostgreSQL trên máy dev. |

```bash
dotnet --list-sdks                                   # phải có 11.0.xxx
dotnet tool install --global dotnet-ef --version 11.*  # hoặc: dotnet tool update ...
```

---

## 2. Chạy PostgreSQL

```bash
docker run -d --name vibe-pg \
  -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=vibecommerce \
  -p 5432:5432 postgres:17
```

Connection string tương ứng:

```
Host=localhost;Port=5432;Database=vibecommerce;Username=postgres;Password=postgres
```

---

## 3. Cấu hình connection string

Các host và chương trình migration đọc `ConnectionStrings:DefaultConnection` và dùng **chung một User Secrets** (`vibecommerce-dev`), nên chỉ cần đặt một lần:

```bash
cd src/Core/VibeCommerce.Migrations
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=vibecommerce;Username=postgres;Password=postgres"
```

Hoặc dùng biến môi trường `ConnectionStrings__DefaultConnection` trong terminal đang chạy. Không ghi mật khẩu vào `appsettings.json`.

Các cấu hình khác (đã đặt sẵn trong `appsettings.Development.json` của các host):

| Khoá | Ý nghĩa | Giá trị khi dev |
|---|---|---|
| `Storage:LocalPath` | Thư mục ảnh upload, **dùng chung** cho các host (mỗi host phục vụ ở `/user-content`) | `<repo>/.data/user-content` |
| `DataProtection:KeysPath` | Nơi lưu khoá mã hoá cookie, để đăng nhập không mất khi khởi động lại | `<repo>/.data/keys/<host>` |
| `FrontStore:BaseUrl` | Địa chỉ công khai của cửa hàng, dùng trong email, cho nút "Xem cửa hàng"/"Xem thử" và ảnh theme ở trang quản trị | `https://localhost:7100` |
| `BackOffice:BaseUrl` | Địa chỉ trang quản trị (chỉ host BackOfficeApi), dùng cho liên kết trong email mời nhân sự và đặt lại mật khẩu nhân sự; để trống thì không gửi được các email này | `http://localhost:5173` |

Thư mục `.data/` đã nằm trong `.gitignore`.

---

## 4. Build và tạo database

Từ thư mục gốc của repo:

```bash
dotnet build VibeCommerce.sln
dotnet run --project src/Core/VibeCommerce.Migrations     # tạo bảng + dữ liệu hệ thống + chuỗi giao diện tiếng Việt
```

Dữ liệu hệ thống gồm tài khoản admin, theme mặc định **Green Store**, tiền tệ **VND** (`vi-VN`, 0 số lẻ) và múi giờ cửa hàng **Asia/Ho_Chi_Minh** (`Global.TimeZoneId`). Database lưu mọi thời điểm theo UTC; giao diện, email và hoá đơn đổi sang múi giờ cửa hàng khi hiển thị.

Migrator cũng nạp dữ liệu địa chỉ (chỉ thêm dòng còn thiếu, giữ nguyên chỗ đã sửa trong trang quản trị): 245 quốc gia (ngoài Việt Nam và Mỹ, các nước tắt sẵn thanh toán/giao hàng: bật nước bạn bán trong **Quốc gia**), các bang của Mỹ, và 34 tỉnh/thành cùng 3.321 phường/xã của Việt Nam theo địa giới từ 1/7/2025 (không còn cấp quận/huyện; Id = mã hành chính, ví dụ TP. Hồ Chí Minh = 79). Nguồn và cách cập nhật khi có nghị quyết mới: `src/Core/Modules/VibeCommerce.Module.Core/Data/Locations/build_vn_units.py`.

---

## 5. Chạy ứng dụng

Mở một terminal cho mỗi host cần chạy:

```bash
dotnet run --project src/FrontStoreWeb/VibeCommerce.FrontStoreWeb    # https://localhost:7100
dotnet run --project src/BackOfficeApi/VibeCommerce.BackOfficeApi    # https://localhost:7200
dotnet run --project src/FrontStoreApi/VibeCommerce.FrontStoreApi # https://localhost:7300 (chỉ cần khi làm client headless)
dotnet run --project src/FrontStorePosApi/VibeCommerce.FrontStorePosApi # https://localhost:7400 (chỉ cần khi làm máy bán hàng)
```

Chạy frontend quản trị trong terminal riêng với `cd src/BackOfficeWeb && npm ci && npm run dev`.

Trong Visual Studio / Rider: chọn *Multiple startup projects* với các project trên. Muốn chỉ mở phần đang làm, dùng solution filter `FrontStoreWeb.slnf`, `BackOfficeApi.slnf` hoặc `FrontStoreApi.slnf`.

| Trang | URL |
|---|---|
| Cửa hàng | https://localhost:7100 |
| Trang quản trị | http://localhost:5173 (tự chuyển tới `/login`) |
| OpenAPI của BackOffice (chỉ khi dev) | https://localhost:7200/openapi/v1.json |
| Tài liệu API cửa hàng (Scalar) | https://localhost:7300/docs (OpenAPI: `/openapi/v1.json`) |

Tài khoản admin: **`admin@vibecommerce.com`** / **`1qazZAQ!`**. Chỉ tài khoản nhân sự (Hệ thống > Nhân sự) đăng nhập được trang quản trị; người bán và người giao hàng dùng cổng riêng trên cửa hàng (xem "Cổng người bán và người giao hàng"). Đăng nhập cửa hàng và trang quản trị là **hai phiên riêng** (cookie `.Vibe.Store` và `.Vibe.BackOffice`). Client của FrontStoreApi không dùng cookie: đăng nhập bằng `POST /store/v1/auth/login` rồi gửi `Authorization: Bearer {accessToken}`; khách chưa đăng nhập gửi header `X-Guest-Token` mà API trả về khi tạo khách. Đăng ký (`POST /store/v1/auth/register`), quên/đặt lại mật khẩu (`auth/forgot-password`, `auth/reset-password`) cần cấu hình gửi email; link trong email trỏ tới `FrontStoreApi:PasswordResetUrl` nếu có, không thì tới trang đặt lại mật khẩu của cửa hàng. Thanh toán qua API: xem `flow` của từng phương thức trong `GET /store/v1/payment-methods` và tài liệu ở `/docs`.

> Nếu trình duyệt cảnh báo chứng chỉ, chạy `dotnet dev-certs https --trust` một lần.

### Nạp dữ liệu mẫu

Database mới chưa có sản phẩm. Dữ liệu mẫu chỉ nạp được trong trang quản trị (cửa hàng không có chức năng này): vào **Trang quản trị > Hệ thống > Dữ liệu mẫu**, chọn bộ dữ liệu rồi bấm **Nạp dữ liệu mẫu** (chỉ admin).

| Bộ dữ liệu | Nội dung | Theme phù hợp |
|---|---|---|
| Rau củ quả (GreenStore) | 24 sản phẩm, 7 danh mục, 5 thương hiệu | Green Store |
| Thời trang (FashionStore) | 24 sản phẩm, có chọn size (80 biến thể), 9 danh mục | Fashion Store |

> Nạp dữ liệu mẫu **xoá toàn bộ** danh mục, sản phẩm, đơn hàng và nội dung hiện có. Chỉ dùng trên môi trường thử nghiệm.

Đổi theme ở **Hệ thống > Giao diện cửa hàng**. Danh sách theme do cửa hàng ghi vào database mỗi lần khởi động (các setting `Theme.Installed.*`), nên cần chạy FrontStoreWeb ít nhất một lần. Nút **Xem thử** mở cửa hàng với `?previewTheme=<Tên>` (lưu trong cookie 1 giờ, `?previewTheme=` để tắt).

Theme **Vibe** có giao diện giống bản Next.js (`src/HeadlessWebClients/FrontStoreWebNextjs`), dùng được với bộ dữ liệu mẫu nào cũng được.

### Sửa trang quản trị hoặc CSS theme

```bash
cd src/BackOfficeWeb && npm install && npm run dev     # http://localhost:5173, proxy API sang https://localhost:7200
npm run build                                                      # ghi vào src/BackOfficeWeb/dist

cd src/FrontStoreWeb && npm install           # một lần: workspace npm chung (các theme + thư viện JS của cửa hàng)
npm run build                                  # build CSS + icon của mọi theme và chép thư viện (Alpine.js, noUiSlider, aspnet-client-validation) vào Core.FrontStoreWeb/wwwroot/vendor (hoặc trong VibeCommerce.Theme.GreenStore: npm run build / npm run watch)
```

Khi đã `npm install` trong `src/FrontStoreWeb`, `dotnet build` tự build lại CSS của theme nếu style hoặc view thay đổi (bỏ qua bằng `-p:SkipThemeAssets=true`). File CSS/JS đã build được commit, nên máy không có Node vẫn build và chạy được.

Thêm theme mới: xem `src/FrontStoreWeb/Themes/README.md`.

### Cửa hàng headless Next.js

`src/HeadlessWebClients/FrontStoreWebNextjs` là cửa hàng Next.js chạy trên FrontStoreApi (cần chạy FrontStoreApi trước):

```bash
cd src/HeadlessWebClients/FrontStoreWebNextjs && npm install && npm run dev   # http://localhost:3000
```

Cấu hình (`.env.local`, mẫu ở `.env.example`) và kiến trúc: xem `README.md` của project. Khi dev, `appsettings.Development.json` của FrontStoreApi đã đặt `FrontStoreApi:PasswordResetUrl` = `http://localhost:3000/reset-password` nên link quên mật khẩu mở trang của web này; production đặt `FrontStoreApi__PasswordResetUrl` theo tên miền thật.

### Máy bán hàng (POS)

App desktop `src/FrontStorePos` (Tauri 2 + React) dùng ở quầy: quét mã vạch, giỏ hàng, thu tiền mặt hoặc chuyển khoản VietQR, in hoá đơn ra máy in nhiệt, mở két, màn hình cho khách. App chỉ nói chuyện với host **FrontStorePosApi**, không vào trang quản trị.

**Cài một lần trên máy dev:** Node 22, Rust (`rustup`, bản stable) và phần cần cho Tauri của hệ điều hành: macOS cần Xcode Command Line Tools; Windows cần "Desktop development with C++" (MSVC) và WebView2 (có sẵn trên Windows 10/11); Linux cần `libwebkit2gtk-4.1-dev libappindicator3-dev librsvg2-dev patchelf`. App gọi `https://localhost:7400` bằng code Rust, nên chứng chỉ dev phải được tin: `dotnet dev-certs https --trust`.

```bash
dotnet run --project src/FrontStorePosApi/VibeCommerce.FrontStorePosApi   # https://localhost:7400 (tài liệu API ở /docs, chỉ khi chạy dev)
cd src/FrontStorePos && npm install && npm run tauri dev                  # mở cửa sổ app (lần đầu build Rust mất vài phút)
```

1. **Trang quản trị:** cấp quyền "Đăng nhập máy bán hàng, mở / đóng ca của mình và bán hàng" (`pos.sell`, nhóm "Bán tại quầy") cho vai trò thu ngân (**Hệ thống > Nhân sự > Vai trò và quyền**; admin có sẵn). Tạo máy ở **Bán hàng > Bán tại quầy > Máy bán hàng**: mã, tên, **kho** (máy bán và trừ tồn ở kho này). Mở máy > tạo mã ghép: mã 8 ký tự, dùng một lần, hết hạn sau 10 phút, hiện kèm địa chỉ máy chủ (`PosApi:PublicUrl` của BackOfficeApi; khi dev là `https://localhost:7400`).
2. **App:** nhập địa chỉ máy chủ, mã ghép và tên máy. Khoá của thiết bị nằm trong Keychain / Credential Manager / Secret Service, không bao giờ hiện ra. Thu hồi thiết bị ở trang quản trị thì app quay về màn hình ghép ngay ở lệnh kế tiếp.
3. **Đăng nhập** bằng tài khoản nhân sự có `pos.sell` (có 2FA thì nhập mã), **mở ca** với số tiền đầu ca, rồi bán: quét mã vạch hoặc gõ tên/mã, F4 chọn khách (Khách lẻ nếu không chọn), F8 tiền mặt, F9 VietQR (cần cài tài khoản nhận tiền ở **Bán tại quầy > Cài đặt**), F10 in lại, Ctrl+Delete huỷ giỏ. Menu "⋮": Thu / chi tiền mặt, Mở két, Đóng ca (đếm tiền, ghi chú khi lệch, in báo cáo ca).
4. **Mất mạng:** banner đỏ hiện sau tối đa 10 giây, vẫn quét được hàng có trong danh mục trên máy, thanh toán bị khoá. Lệnh bán đang gửi mà mất mạng thì chuyển sang "Đang xác nhận" và tự gửi lại cùng mã khi có mạng, nên không tạo đơn trùng. Giỏ hàng lưu trên máy, tắt app mở lại vẫn còn.

**Máy in hoá đơn và két** (menu "⋮" > Cài đặt máy, lưu riêng cho từng máy tính): máy in nhiệt ESC/POS khổ 80 mm hoặc 58 mm.
- Máy in mạng: nhập IP (cổng 9100 mặc định, ví dụ `192.168.1.50` hoặc `192.168.1.50:9100`).
- Máy in USB: cài máy in trong hệ điều hành rồi chọn trong danh sách. macOS/Linux thêm máy in trong CUPS (System Settings > Printers, hoặc `lpadmin -p XP80 -E -v usb://… -m raw`); app gửi lệnh thô (`lp -o raw`). Windows dùng driver của hãng; app gửi kiểu RAW qua spooler.
- Két nối vào cổng két của máy in; đổi "Chân mở két" sang 5 nếu két không mở. "In thử" in chữ tiếng Việt có dấu, viền giấy và một mã QR.
- Logo và mã QR cuối hoá đơn đặt ở **Bán tại quầy > Cài đặt** (logo chọn trong Thư viện ảnh; đường dẫn QR có thể chứa `{orderId}`), cùng dòng đầu, dòng cuối và mã số thuế.
- In lỗi (máy in tắt, hết giấy) không làm hỏng đơn: app báo lỗi, đơn vẫn còn, in lại ở "Đơn trong ca" hoặc F10.

**Màn hình cho khách:** máy có từ hai màn hình thì chọn màn hình phụ trong Cài đặt máy; app mở một cửa sổ toàn màn hình ở đó, hiện giỏ hàng và tổng tiền, mã VietQR khi chuyển khoản, lời cảm ơn và tiền thối khi xong. Máy một màn hình thì mã VietQR hiện ở màn hình chính.

Kiểm tra: `npm run typecheck && npm run lint && npm test && npm run check:i18n` trong `src/FrontStorePos`; `cargo test` trong `src/FrontStorePos/src-tauri` và `src/FrontStorePos/src-tauri/plugins/printer`. Thử in không cần máy in thật: chạy một chương trình nhận TCP ở `127.0.0.1:9100` (trình giả lập ESC/POS) và đặt máy in mạng `127.0.0.1`.

---

## 6. Test

```bash
dotnet test VibeCommerce.sln
dotnet test test/VibeCommerce.ArchitectureTests          # luật tách Core / BackOffice / FrontStore / FrontStoreWeb / FrontStoreApi / FrontStorePosApi
dotnet test test/VibeCommerce.Module.Core.Tests --filter "FullyQualifiedName~TenClass.TenMethod"
```

---

## 7. Triển khai lên VPS Linux

Mô hình: một VPS Linux x64 chạy PostgreSQL, các service systemd (Kestrel chỉ nghe `127.0.0.1`) và Caddy làm reverse proxy + HTTPS cho hai tên miền, ví dụ `shop.example.vn` (cửa hàng) và `admin.example.vn` (quản trị). Các file mẫu nằm trong `deploy/`.

1. **Cài đặt trên VPS:** .NET 11 ASP.NET Core Runtime, PostgreSQL, Caddy. Hoá đơn PDF được in bằng Chromium chạy ngầm (PuppeteerSharp): cài `sudo apt install -y chromium fonts-noto-core` (font Noto để hiển thị tiếng Việt) và đặt `Pdf__ChromiumPath=/usr/bin/chromium` trong file env (bản Ubuntu dùng snap thì đường dẫn là `/snap/bin/chromium`). Nếu không cài, lần in đầu tiên sẽ tự tải một bản Chrome (~170 MB) về `Pdf__DownloadPath`. Trên máy dev macOS/Windows, Google Chrome có sẵn sẽ được dùng tự động.
2. **Tạo user và thư mục:**
   ```bash
   sudo useradd --system --home /opt/vibecommerce vibecommerce
   sudo mkdir -p /opt/vibecommerce /var/lib/vibecommerce/user-content /var/lib/vibecommerce/keys /etc/vibecommerce
   sudo chown -R vibecommerce: /var/lib/vibecommerce
   ```
3. **Cấu hình:** chép `deploy/vibecommerce.env.example` thành `/etc/vibecommerce/vibecommerce.env`, điền chuỗi kết nối và tên miền (`chmod 640`, owner `root:vibecommerce`).
4. **Build** (trên máy dev hoặc CI): `./deploy/publish.sh` tạo `artifacts/backoffice`, `artifacts/backoffice-web`, `artifacts/frontstore`, `artifacts/storeapi`, `artifacts/posapi`, `artifacts/migrations` cho `linux-x64`. Chép các thư mục này vào `/opt/vibecommerce/`.
5. **Áp migration** (mỗi lần cập nhật phiên bản, trước khi khởi động lại):
   ```bash
   cd /opt/vibecommerce/migrations
   sudo -u vibecommerce bash -c 'set -a; . /etc/vibecommerce/vibecommerce.env; set +a; dotnet VibeCommerce.Migrations.dll'
   ```
   Bước này cũng nạp chuỗi giao diện đi kèm mã nguồn (chỉ thêm dòng còn thiếu, không ghi đè bản dịch đã sửa trong quản trị). PostgreSQL cần có ICU (collation `vi-VN-x-icu`, có sẵn trong gói PostgreSQL thông thường) để sắp xếp tiếng Việt.
6. **Service:** chép `deploy/systemd/*.service` vào `/etc/systemd/system/`, rồi `sudo systemctl enable --now vibecommerce-frontstore vibecommerce-backoffice` (thêm `vibecommerce-storeapi` nếu dùng API headless; cửa hàng có thể giới hạn origin bằng `FrontStoreApi__AllowedOrigins__0=…` trong file env; thêm `vibecommerce-posapi` nếu dùng máy bán hàng, cổng 5400, và đặt `PosApi__PublicUrl=https://pos.example.vn` trong file env để trang quản trị hiện địa chỉ này cạnh mã ghép).
7. **Reverse proxy:** chép `deploy/Caddyfile` vào `/etc/caddy/Caddyfile` (sửa tên miền), `sudo systemctl reload caddy`. Caddy phục vụ frontend quản trị từ `/opt/vibecommerce/backoffice-web` và proxy `/api/*`, `/user-content/*` về BackOfficeApi cùng origin. Caddy tự lấy chứng chỉ HTTPS (API headless ở tên miền riêng, ví dụ `api.example.vn`; máy bán hàng ở `pos.example.vn`: `/pos/v1/*` và `/user-content/*` về FrontStorePosApi, `/releases/*` là bản cập nhật của app POS).
8. **Backup:** `pg_dump` hằng ngày và thư mục `/var/lib/vibecommerce/user-content`, đẩy ra ngoài VPS. Firewall chỉ mở 80/443 (và SSH).

**Phát hành app máy bán hàng.** Workflow `.github/workflows/pos-release.yml` build bản cài Windows (`.msi`, `.exe`), macOS Apple silicon và Intel (`.dmg`) và Linux (`.deb`, `.AppImage`, `.rpm`) khi đẩy tag `pos-vX.Y.Z` (bản nháp trên GitHub Releases), hoặc chạy tay (bản cài nằm trong artifact của lần chạy).
- **Cập nhật tự động** cần một cặp khoá ký: `cd src/FrontStorePos && npm run tauri signer generate -- -w ~/.tauri/vibe-pos.key`. Lưu khoá riêng vào secret `TAURI_SIGNING_PRIVATE_KEY` (mật khẩu vào `TAURI_SIGNING_PRIVATE_KEY_PASSWORD`), khoá công khai vào biến `POS_UPDATER_PUBKEY`, và `POS_UPDATER_ENDPOINT=https://pos.example.vn/releases/latest.json`. Mất khoá riêng thì các máy đã cài không nhận được bản mới nữa (phải cài lại bằng tay): cất một bản sao an toàn.
- Mỗi tag có artifact `pos-releases-pos-vX.Y.Z` (`releases/latest.json` + `releases/X.Y.Z/*`); giải nén vào `/opt/vibecommerce/` trên máy chủ. App kiểm tra bản mới khi mở và sau khi đóng ca (không hỏi khi đang có giỏ hàng hay lệnh bán chờ), tải về, kiểm chữ ký rồi khởi động lại. Gói bị sửa (chữ ký không khớp) bị từ chối.
- Ký mã: macOS cần chứng chỉ Developer ID và notarize (secret `APPLE_CERTIFICATE`, `APPLE_CERTIFICATE_PASSWORD`, `APPLE_SIGNING_IDENTITY`, `APPLE_ID`, `APPLE_PASSWORD`, `APPLE_TEAM_ID`); thiếu thì bản cài vẫn chạy nhưng macOS hỏi xác nhận khi mở lần đầu (chuột phải > Open). Windows chưa ký thì SmartScreen cảnh báo ("More info" > "Run anyway").

Ngôn ngữ của cửa hàng quản lý ở **Quản trị > Hệ thống > Ngôn ngữ**: ngôn ngữ mặc định (tiếng Việt) có địa chỉ không kèm mã, mỗi ngôn ngữ khác có địa chỉ riêng như `/en/`. Thêm, tắt hay đổi ngôn ngữ mặc định có hiệu lực ngay ở mọi host, không cần khởi động lại.

### Cổng người bán và người giao hàng

Người bán (vendor) và người giao hàng (shipper: nhân viên giao hàng của shop hoặc tài xế thuê ngoài, hãng "Tự giao / nhập tay") **không vào trang quản trị**. Họ đăng nhập ở cổng riêng trên cửa hàng, chỉ thấy dữ liệu của chính mình:

| Cổng | Cửa hàng (theme) | API headless |
|---|---|---|
| Người bán (chỉ xem: đơn, sản phẩm, tồn kho, vận đơn) | `https://localhost:7100/vendor` | `/store/v1/vendor/...` (đăng nhập `/store/v1/vendor/auth/login`) |
| Người giao hàng (đơn cần lấy / đang giao / đã xong, cập nhật bước giao, thu COD, chia sẻ vị trí) | `https://localhost:7100/shipper` | `/store/v1/shipper/...` (đăng nhập `/store/v1/shipper/auth/login`) |

- Tạo tài khoản trong trang quản trị: **Bán hàng > Vận đơn > Người giao hàng** và **Bán hàng > Người bán** (mở người bán > "Tài khoản cổng người bán"). Đặt mật khẩu ngay hoặc gửi email mời; link mời / đặt lại mật khẩu trỏ tới `FrontStore:BaseUrl` + `/vendor/reset-password` hoặc `/shipper/reset-password`, nên cần cấu hình `FrontStore:BaseUrl` và gửi email.
- Giao vận đơn cho người giao hàng: mở vận đơn hãng "Tự giao / nhập tay" > mục "Người giao hàng" (hoặc chọn ngay khi tạo vận đơn). Người giao hàng báo "Đã lấy hàng", "Đang giao", "Đã giao" (đơn COD phải xác nhận đã thu tiền), "Giao không thành công", "Đang hoàn" (hai bước sau cần lý do); "Đã hoàn" và "Huỷ" vẫn do nhân viên. Khi họ nộp tiền COD, nhân viên bấm "Ghi nhận đã nộp" ở dòng "Thu hộ (COD)" của vận đơn; danh sách Người giao hàng cho biết ai đang giữ tiền COD.
- Chia sẻ vị trí trên điện thoại cần HTTPS (trình duyệt chỉ cho phép định vị trên trang bảo mật).
- Người bán gán cho sản phẩm và kho ở trường "Người bán" (kho đã có hàng tồn thì không đổi người bán được).
- Một email chỉ dùng cho một loại tài khoản: khách hàng, nhân sự, người bán hoặc người giao hàng. Tài khoản người bán / người giao hàng đăng nhập cửa hàng thì được đưa về cổng của mình, không mua hàng được.

### Giao hàng GHN, GrabExpress và bản đồ

Cấu hình ở **Quản trị > Hệ thống > Vận chuyển** (cần quyền Hệ thống "Giao diện, thanh toán, vận chuyển, thuế và quốc gia"):

- **Giao Hàng Nhanh (GHN):** lấy Token API và Shop ID trong trang quản lý GHN (thử nghiệm: tài khoản ở `5sao.ghn.dev`, bật "Môi trường thử" để gọi `dev-online-gateway.ghn.vn`). Bấm "Kiểm tra kết nối" rồi chọn cửa hàng, bật GHN và lưu. Kho gửi cần có **phường / xã** và **số điện thoại** (Kho > Danh sách kho).
- **GrabExpress (giao nhanh nội thành):** cần hợp đồng GrabExpress for Business để có Client ID / Client secret trên GrabPlatform. Grab giao theo toạ độ: ghim vị trí kho trên bản đồ (Kho > Danh sách kho > "Vị trí trên bản đồ"); điểm giao được tìm theo địa chỉ khách, nhân viên kiểm tra và kéo ghim khi tạo vận đơn.
- **Webhook (trạng thái tự cập nhật):** dán địa chỉ hiện trong hộp cấu hình vào trang của hãng: GHN `https://shop.example.vn/shipping/webhooks/ghn?token=…`, Grab `https://shop.example.vn/shipping/webhooks/grabexpress` với "secret" (Grab gửi trong header `Authorization`). Địa chỉ phải là HTTPS công khai, nên máy dev không nhận được webhook (có thể dùng tunnel). Không có webhook vẫn chạy được: BackOfficeApi tự hỏi hãng mỗi `Shipments.SyncMinutes` phút, đơn Grab đang giao mỗi `LiveSyncSeconds` giây, và nút "Cập nhật từ hãng" hỏi ngay.
- **Bản đồ:** mặc định dùng Leaflet + tile của OpenStreetMap và Nominatim để tìm địa chỉ (tối đa 1 yêu cầu/giây). Lượng truy cập của một cửa hàng là phù hợp với chính sách của OpenStreetMap; khi lưu lượng lớn hãy đổi sang nhà cung cấp tile hoặc máy chủ tile riêng (hộp "Cài đặt giao hàng": `Maps.TileUrl`, `Maps.Attribution`, `Maps.GeocoderUrl`; để trống địa chỉ geocoder thì nhân viên ghim tay).
- Huỷ vận đơn (hoặc hãng báo huỷ / đã hoàn hàng) thì hàng tự nhập lại kho đã xuất và đơn hàng quay về trạng thái trước khi giao; giao đủ mọi kiện thì đơn chuyển sang trạng thái đặt ở `Shipments.DeliveredOrderStatus`.

Các host dùng chung schema, nên luôn deploy **cùng một phiên bản** cho tất cả (migration nên tương thích ngược: thêm cột trước, xoá cột ở bản sau). Tác vụ nền (tự huỷ đơn quá hạn thanh toán) chỉ chạy ở BackOfficeApi.

---

## 8. Lỗi thường gặp

| Lỗi | Cách xử lý |
|---|---|
| `A compatible .NET SDK was not found` | Chưa cài .NET 11 SDK, xem mục 1. |
| `relation "t_vibecommerce_core_app_settings" does not exist` khi khởi động | Chưa áp migration: `dotnet run --project src/Core/VibeCommerce.Migrations`. |
| `function unaccent(...) does not exist` | Tài khoản DB không tạo được extension. Chạy một lần bằng superuser: `CREATE EXTENSION unaccent;`. |
| `Invalid modules.json: ... depends on ...` | Thêm module còn thiếu vào `modules.json` của host (và `ProjectReference` trong csproj). |
| Trang quản trị báo hết phiên đăng nhập liên tục | Phải chạy qua HTTPS; kiểm tra `DataProtection:KeysPath` ghi được. |
| Ảnh upload ở trang quản trị không hiện ở cửa hàng | Các host phải trỏ `Storage:LocalPath` về cùng một thư mục. |
| Đổi cài đặt/theme/bản dịch ở trang quản trị nhưng cửa hàng chưa đổi | Cửa hàng nhận thay đổi qua PostgreSQL `LISTEN/NOTIFY`; xem log `Change notification received`. Kết nối DB của cửa hàng phải mở được. |
| Hoá đơn PDF lỗi `Failed to launch browser` / `Pdf:ChromiumPath does not exist` | Chưa có Chromium hoặc đường dẫn sai: cài `chromium` (mục 7.1) và kiểm tra `Pdf__ChromiumPath`. Nếu lỗi sandbox thì giữ mặc định `Pdf__Sandbox=false`. Chữ tiếng Việt bị ô vuông: cài `fonts-noto-core`. |
