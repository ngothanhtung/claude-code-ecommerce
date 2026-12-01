# Hướng dẫn setup, chạy và triển khai SimplCommerce

SimplCommerce là hệ thống thương mại điện tử dạng *modular monolith* viết bằng ASP.NET Core 11 và Entity Framework Core 11 (`net11.0`), dùng **PostgreSQL**, chạy trên **Linux** (macOS/Windows dùng để phát triển).

Ứng dụng gồm hai web host dùng chung một database:

| Host | Thư mục | Vai trò | Cổng khi dev |
|---|---|---|---|
| **FrontStoreWeb** | `src/FrontStore/SimplCommerce.FrontStoreWeb` | Cửa hàng (MVC + Razor, theme Green Store / Fashion Store) | https://localhost:7100 |
| **BackOfficeHost** | `src/BackOffice/SimplCommerce.BackOfficeHost` | Trang quản trị (React) + API JSON cho trang quản trị | https://localhost:7200 |

Ngoài ra có **SimplCommerce.Migrations** (`src/Core/SimplCommerce.Migrations`): chương trình console áp migration vào database, chạy trước khi khởi động hai host.

---

## 1. Yêu cầu

| Công cụ | Phiên bản | Ghi chú |
|---|---|---|
| .NET SDK | **11.0.x** (≥ 11.0.100) | `global.json` yêu cầu `11.0.100` với `rollForward: latestFeature`. |
| dotnet-ef | 11.x | Chỉ cần khi tạo migration mới. |
| PostgreSQL | 15+ (khuyến nghị 17) | Cần extension `unaccent` (có sẵn trong bản PostgreSQL chuẩn và image Docker `postgres`). |
| Node.js | 22+ | Chỉ cần khi sửa trang quản trị (`backoffice-web`) hoặc CSS theme (`theme-src`). Kết quả build đã commit sẵn. |
| Docker | bất kỳ | Cách nhanh nhất để có PostgreSQL trên máy dev. |

```bash
dotnet --list-sdks                                   # phải có 11.0.xxx
dotnet tool install --global dotnet-ef --version 11.*  # hoặc: dotnet tool update ...
```

---

## 2. Chạy PostgreSQL

```bash
docker run -d --name simpl-pg \
  -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=simplcommerce \
  -p 5432:5432 postgres:17
```

Connection string tương ứng:

```
Host=localhost;Port=5432;Database=simplcommerce;Username=postgres;Password=postgres
```

---

## 3. Cấu hình connection string

Cả hai host và chương trình migration đọc `ConnectionStrings:DefaultConnection` và dùng **chung một User Secrets** (`simplcommerce-dev`), nên chỉ cần đặt một lần:

```bash
cd src/Core/SimplCommerce.Migrations
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=simplcommerce;Username=postgres;Password=postgres"
```

Hoặc dùng biến môi trường `ConnectionStrings__DefaultConnection` trong terminal đang chạy. Không ghi mật khẩu vào `appsettings.json`.

Các cấu hình khác (đã đặt sẵn trong `appsettings.Development.json` của hai host):

| Khoá | Ý nghĩa | Giá trị khi dev |
|---|---|---|
| `Storage:LocalPath` | Thư mục ảnh upload, **dùng chung** cho hai host (mỗi host phục vụ ở `/user-content`) | `<repo>/.data/user-content` |
| `DataProtection:KeysPath` | Nơi lưu khoá mã hoá cookie, để đăng nhập không mất khi khởi động lại | `<repo>/.data/keys/<host>` |
| `FrontStore:BaseUrl` | Địa chỉ công khai của cửa hàng, dùng trong email và cho nút "Xem cửa hàng"/"Xem thử" ở trang quản trị | `https://localhost:7100` |
| `FrontStore:ContentRootPath` (BackOffice) | Thư mục của FrontStoreWeb, để trang quản trị đọc/đổi theme | `../../FrontStore/SimplCommerce.FrontStoreWeb` |

Thư mục `.data/` đã nằm trong `.gitignore`.

---

## 4. Build và tạo database

Từ thư mục gốc của repo:

```bash
dotnet build SimplCommerce.sln
dotnet run --project src/Core/SimplCommerce.Migrations     # tạo bảng + dữ liệu hệ thống
```

Dữ liệu hệ thống gồm tài khoản admin, theme mặc định **Green Store**, tiền tệ **VND** (`vi-VN`, 0 số lẻ) và múi giờ cửa hàng **Asia/Ho_Chi_Minh** (`Global.TimeZoneId`). Database lưu mọi thời điểm theo UTC; giao diện, email và hoá đơn đổi sang múi giờ cửa hàng khi hiển thị.

### (Tuỳ chọn) Dữ liệu tỉnh/thành Việt Nam, quốc gia, bản dịch

```bash
psql "postgresql://postgres:postgres@localhost:5432/simplcommerce" -f src/Database/StaticData-VN.sql
```

Xem `src/Database/README.md`. Script chạy lại nhiều lần vẫn an toàn.

---

## 5. Chạy ứng dụng

Mở hai terminal:

```bash
dotnet run --project src/FrontStore/SimplCommerce.FrontStoreWeb   # https://localhost:7100
dotnet run --project src/BackOffice/SimplCommerce.BackOfficeHost  # https://localhost:7200
```

Trong Visual Studio / Rider: chọn *Multiple startup projects* với hai project trên. Muốn chỉ mở phần đang làm, dùng solution filter `FrontStore.slnf` hoặc `BackOffice.slnf`.

| Trang | URL |
|---|---|
| Cửa hàng | https://localhost:7100 |
| Trang quản trị | https://localhost:7200 (tự chuyển tới `/login`) |
| OpenAPI của BackOffice (chỉ khi dev) | https://localhost:7200/openapi/v1.json |

Tài khoản admin: **`admin@simplcommerce.com`** / **`1qazZAQ!`**. Chỉ tài khoản có vai trò `admin` hoặc `vendor` đăng nhập được trang quản trị. Đăng nhập cửa hàng và trang quản trị là **hai phiên riêng** (cookie `.Simpl.Store` và `.Simpl.BackOffice`).

> Nếu trình duyệt cảnh báo chứng chỉ, chạy `dotnet dev-certs https --trust` một lần.

### Nạp dữ liệu mẫu

Database mới chưa có sản phẩm. Dữ liệu mẫu chỉ nạp được trong trang quản trị (cửa hàng không có chức năng này): vào **Trang quản trị > Hệ thống > Dữ liệu mẫu**, chọn bộ dữ liệu rồi bấm **Nạp dữ liệu mẫu** (chỉ admin).

| Bộ dữ liệu | Nội dung | Theme phù hợp |
|---|---|---|
| Rau củ quả (GreenStore) | 24 sản phẩm, 7 danh mục, 5 nhà vườn | Green Store |
| Thời trang (FashionStore) | 24 sản phẩm, có chọn size (80 biến thể), 9 danh mục | Fashion Store |
| Fashion, Phones | Bộ mẫu gốc (tiếng Anh) của SimplCommerce | |

> Nạp dữ liệu mẫu **xoá toàn bộ** danh mục, sản phẩm, đơn hàng và nội dung hiện có. Chỉ dùng trên môi trường thử nghiệm.

Đổi theme ở **Hệ thống > Giao diện cửa hàng**. Nút **Xem thử** mở cửa hàng với `?previewTheme=<Tên>` (lưu trong cookie 1 giờ, `?previewTheme=` để tắt).

### Sửa trang quản trị hoặc CSS theme

```bash
cd src/BackOffice/backoffice-web && npm install && npm run dev     # http://localhost:5173, proxy API sang https://localhost:7200
npm run build                                                      # ghi vào BackOfficeHost/wwwroot (commit kết quả)

cd src/FrontStore/theme-src/GreenStore && npm install && npm run build   # tương tự cho FashionStore
```

---

## 6. Test

```bash
dotnet test SimplCommerce.sln
dotnet test test/SimplCommerce.ArchitectureTests          # luật tách Core / BackOffice / FrontStore
dotnet test test/SimplCommerce.Module.Core.Tests --filter "FullyQualifiedName~TenClass.TenMethod"
```

---

## 7. Triển khai lên VPS Linux

Mô hình: một VPS Linux x64 chạy PostgreSQL, hai service systemd (Kestrel chỉ nghe `127.0.0.1`) và Caddy làm reverse proxy + HTTPS cho hai tên miền, ví dụ `shop.example.vn` (cửa hàng) và `admin.example.vn` (quản trị). Các file mẫu nằm trong `deploy/`.

1. **Cài đặt trên VPS:** .NET 11 ASP.NET Core Runtime, PostgreSQL, Caddy. Nếu dùng hoá đơn PDF, cài thêm thư viện cho wkhtmltox: `sudo apt install -y libfontconfig1 libxrender1 libxext6 libjpeg-turbo8 fontconfig`.
2. **Tạo user và thư mục:**
   ```bash
   sudo useradd --system --home /opt/simplcommerce simplcommerce
   sudo mkdir -p /opt/simplcommerce /var/lib/simplcommerce/user-content /var/lib/simplcommerce/keys /etc/simplcommerce
   sudo chown -R simplcommerce: /var/lib/simplcommerce
   ```
3. **Cấu hình:** chép `deploy/simplcommerce.env.example` thành `/etc/simplcommerce/simplcommerce.env`, điền chuỗi kết nối và tên miền (`chmod 640`, owner `root:simplcommerce`).
4. **Build** (trên máy dev hoặc CI): `./deploy/publish.sh` tạo `artifacts/backoffice`, `artifacts/frontstore`, `artifacts/migrations` cho `linux-x64`. Chép ba thư mục này vào `/opt/simplcommerce/`.
5. **Áp migration** (mỗi lần cập nhật phiên bản, trước khi khởi động lại):
   ```bash
   cd /opt/simplcommerce/migrations
   sudo -u simplcommerce bash -c 'set -a; . /etc/simplcommerce/simplcommerce.env; set +a; dotnet SimplCommerce.Migrations.dll'
   ```
6. **Service:** chép `deploy/systemd/*.service` vào `/etc/systemd/system/`, rồi `sudo systemctl enable --now simplcommerce-frontstore simplcommerce-backoffice`.
7. **Reverse proxy:** chép `deploy/Caddyfile` vào `/etc/caddy/Caddyfile` (sửa tên miền), `sudo systemctl reload caddy`. Caddy tự lấy chứng chỉ HTTPS.
8. **Backup:** `pg_dump` hằng ngày và thư mục `/var/lib/simplcommerce/user-content`, đẩy ra ngoài VPS. Firewall chỉ mở 80/443 (và SSH).

Hai host dùng chung schema, nên luôn deploy **cùng một phiên bản** cho cả hai (migration nên tương thích ngược: thêm cột trước, xoá cột ở bản sau). Tác vụ nền (tự huỷ đơn quá hạn thanh toán) chỉ chạy ở BackOfficeHost.

---

## 8. Lỗi thường gặp

| Lỗi | Cách xử lý |
|---|---|
| `A compatible .NET SDK was not found` | Chưa cài .NET 11 SDK, xem mục 1. |
| `relation "Core_AppSetting" does not exist` khi khởi động | Chưa áp migration: `dotnet run --project src/Core/SimplCommerce.Migrations`. |
| `function unaccent(...) does not exist` | Tài khoản DB không tạo được extension. Chạy một lần bằng superuser: `CREATE EXTENSION unaccent;`. |
| `Invalid modules.json: ... depends on ...` | Thêm module còn thiếu vào `modules.json` của host (và `ProjectReference` trong csproj). |
| Trang quản trị báo hết phiên đăng nhập liên tục | Phải chạy qua HTTPS; kiểm tra `DataProtection:KeysPath` ghi được. |
| Ảnh upload ở trang quản trị không hiện ở cửa hàng | Hai host phải trỏ `Storage:LocalPath` về cùng một thư mục. |
| Đổi cài đặt/theme/bản dịch ở trang quản trị nhưng cửa hàng chưa đổi | Cửa hàng nhận thay đổi qua PostgreSQL `LISTEN/NOTIFY`; xem log `Change notification received`. Kết nối DB của cửa hàng phải mở được. |
| Hoá đơn PDF lỗi `Unable to load shared library 'libwkhtmltox'` | wkhtmltox chỉ có bản x64 (không chạy trên Mac Apple Silicon). Trên Linux x64 cài các gói ở mục 7.1. |
