# Hướng dẫn setup và chạy SimplCommerce

SimplCommerce là hệ thống thương mại điện tử dạng *modular monolith* viết bằng ASP.NET Core 11 và Entity Framework Core 11 (target `net11.0`). Mặc định project dùng **SQL Server**.

---

## 1. Yêu cầu

| Công cụ | Phiên bản | Ghi chú |
|---|---|---|
| .NET SDK | **11.0.x** (≥ 11.0.100) | Bắt buộc. File `global.json` yêu cầu SDK `11.0.100` với `rollForward: latestFeature`, nên mọi SDK 11.0.x từ 11.0.100 trở lên đều dùng được; **SDK 8, 9, 10 thì không**. |
| dotnet-ef | 11.x | Dùng để tạo database bằng migrations. Phải cùng major với EF Core trong project. |
| SQL Server | 2019 / 2022 | Trên macOS/Linux thì chạy bằng Docker |
| Docker Desktop | bất kỳ | Chỉ cần nếu chạy SQL Server bằng Docker |

Kiểm tra SDK đã cài:

```bash
dotnet --list-sdks
```

Nếu chưa có dòng `11.0.xxx`, tải installer tại https://dotnet.microsoft.com/download/dotnet/11.0. Trên Mac chip Apple Silicon chọn bản **Arm64**, trên Mac Intel chọn **x64**. Hoặc dùng Homebrew:

```bash
brew install --cask dotnet-sdk
```

Installer cài vào `/usr/local/share/dotnet` và cần quyền admin (`sudo`).

Cài công cụ EF Core:

```bash
dotnet tool install --global dotnet-ef --version 11.*
# nếu đã cài bản cũ (8.x, 9.x...) thì cập nhật:
dotnet tool update --global dotnet-ef --version 11.*
```

Kiểm tra: `dotnet ef --version` phải ra `11.x`.

> Nếu báo `dotnet-ef: command not found`, hãy thêm `~/.dotnet/tools` vào `PATH`:
> `export PATH="$PATH:$HOME/.dotnet/tools"`

---

## 2. Chuẩn bị SQL Server

### Cách A: macOS / Linux với Docker (khuyến nghị)

```bash
docker run -d --name simpl-sql \
  -e "ACCEPT_EULA=Y" \
  -e "MSSQL_SA_PASSWORD=Simpl@12345" \
  -p 1433:1433 \
  mcr.microsoft.com/mssql/server:2022-latest
```

- Trên Mac chip Apple Silicon (M1/M2/M3...), cần bật **"Use Rosetta for x86/amd64 emulation"** trong Docker Desktop → Settings → General.
- Mật khẩu `sa` phải đủ mạnh (≥ 8 ký tự, có chữ hoa, chữ thường, số và ký tự đặc biệt), nếu không container sẽ tự dừng.
- Xem log nếu container không lên: `docker logs simpl-sql`

Connection string tương ứng:

```
Server=localhost,1433;Database=SimplCommerce;User Id=sa;Password=Simpl@12345;TrustServerCertificate=true;MultipleActiveResultSets=true
```

### Cách B: Windows với SQL Server / LocalDB

Connection string mặc định trong `appsettings.json` dùng Windows Authentication:

```
Server=.;Database=SimplCommerce;Trusted_Connection=True;TrustServerCertificate=true;MultipleActiveResultSets=true
```

Nếu dùng LocalDB của Visual Studio:

```
Server=(localdb)\\mssqllocaldb;Database=SimplCommerce;Trusted_Connection=True;TrustServerCertificate=true;MultipleActiveResultSets=true
```

---

## 3. Cấu hình connection string

Ứng dụng đọc `ConnectionStrings:DefaultConnection`. Có 3 cách cấu hình, chọn **một**:

**a) Biến môi trường (nhanh, không sửa file):**

```bash
export ConnectionStrings__DefaultConnection="Server=localhost,1433;Database=SimplCommerce;User Id=sa;Password=Simpl@12345;TrustServerCertificate=true;MultipleActiveResultSets=true"
```

Biến này chỉ có hiệu lực trong terminal hiện tại, nên chạy cả bước 4 và bước 5 trong cùng terminal đó.

**b) User Secrets (khuyến nghị cho máy dev, không bị commit lên git):**

```bash
cd src/SimplCommerce.WebHost
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=SimplCommerce;User Id=sa;Password=Simpl@12345;TrustServerCertificate=true;MultipleActiveResultSets=true"
```

**c) Sửa trực tiếp** `src/SimplCommerce.WebHost/appsettings.json`. Lưu ý không commit mật khẩu lên git.

---

## 4. Build và tạo database

Từ thư mục gốc của repo:

```bash
dotnet restore
dotnet build
```

Tạo database và schema bằng migrations có sẵn trong `src/SimplCommerce.WebHost/Migrations`:

```bash
cd src/SimplCommerce.WebHost
dotnet ef database update
```

Lệnh này tự tạo database `SimplCommerce` (nếu chưa có), tạo toàn bộ bảng và dữ liệu hệ thống, bao gồm tài khoản admin. Mặc định khi init:

- Theme: **Green Store** (cửa hàng rau củ quả). Theme thứ hai là **Fashion Store** (thời trang), đổi trong trang quản trị.
- Tiền tệ: **VND** (`vi-VN`, 0 số lẻ).

Các giá trị này nằm trong `CoreSeedData.cs` và migration `GreenStoreDefaults`. Lưu ý: chạy `database update` trên một DB đã có sẵn cũng sẽ đặt lại theme và tiền tệ về các giá trị trên.

> Trên Windows với Visual Studio: mở **Package Manager Console**, chọn Default project là `SimplCommerce.WebHost`, rồi gõ `Update-Database`.

### Nạp dữ liệu mẫu (sản phẩm, danh mục, banner)

Database mới chưa có sản phẩm. Chạy app (mục 5), mở trang chủ: ở cuối trang có khung **Nạp dữ liệu mẫu**. Chọn bộ dữ liệu rồi bấm nạp. Khung này chỉ hiện khi cửa hàng còn trống hoặc khi đăng nhập bằng tài khoản admin.

| Bộ dữ liệu | Nội dung | Theme phù hợp |
|---|---|---|
| Rau củ quả (Green Store) | 24 sản phẩm rau củ quả, 7 danh mục, 5 nhà vườn | Green Store |
| Thời trang (Fashion Store) | 24 sản phẩm quần áo, giày, phụ kiện; quần áo và giày có chọn size (80 biến thể); 9 danh mục, 5 thương hiệu | Fashion Store |

Mỗi bộ đều có banner, widget trang chủ, trang Hỗ trợ / Giới thiệu và vài đánh giá. Ảnh lấy từ Unsplash (Unsplash License), danh sách tác giả ở `src/Modules/SimplCommerce.Module.SampleData/SampleContent/<Bộ dữ liệu>/CREDITS.md`.

Nạp dữ liệu mẫu không đổi theme. Muốn dùng Fashion Store, vào **/admin > Giao diện cửa hàng** và bấm **Áp dụng**.

> Nạp dữ liệu mẫu sẽ **xoá toàn bộ** danh mục, sản phẩm, đơn hàng và nội dung hiện có. Chỉ dùng trên môi trường thử nghiệm.

### (Tuỳ chọn) Nạp dữ liệu tỉnh/thành Việt Nam

Thư mục `src/Database` có các script dữ liệu tĩnh theo quốc gia. Ví dụ, nạp dữ liệu Việt Nam vào SQL Server chạy bằng Docker:

```bash
docker cp src/Database/StaticData-VN.sql simpl-sql:/tmp/
docker exec -it simpl-sql /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P 'Simpl@12345' -C -d SimplCommerce -i /tmp/StaticData-VN.sql
```

(Trên Windows có thể mở file bằng SQL Server Management Studio và chạy.)

---

## 5. Chạy ứng dụng

```bash
cd src/SimplCommerce.WebHost
dotnet run
```

Hoặc trong Visual Studio / Rider: chọn `SimplCommerce.WebHost` làm Startup Project rồi nhấn `Ctrl + F5`.

Sau khi chạy, truy cập:

| Trang | URL |
|---|---|
| Cửa hàng (storefront) | https://localhost:49206 (hoặc http://localhost:49208) |
| Trang quản trị (mới, React + shadcn/ui) | https://localhost:49206/admin |
| Trang quản trị cũ (AngularJS, dự phòng) | https://localhost:49206/legacy-admin |
| Swagger (tài liệu API) | https://localhost:49206/swagger |

Tài khoản admin có sẵn:

- **Email:** `admin@simplcommerce.com`
- **Mật khẩu:** `1qazZAQ!`

> Trang quản trị cần chạy qua **HTTPS**: cookie đăng nhập không được trình duyệt lưu trên HTTP thường.
>
> Trang quản trị mới có đủ chức năng của trang cũ (trừ mục "Giao diện online" vì máy chủ chợ giao diện của SimplCommerce đã ngừng). Trình soạn thảo nội dung là Tiptap; HTML được lọc lại ở server khi lưu.
>
> Muốn dịch nội dung (sản phẩm, danh mục, trang) hoặc chữ trên giao diện, cần thêm ngôn ngữ thứ hai vào bảng `Localization_Culture` (ví dụ `vi-VN`, `Tiếng Việt`) rồi khởi động lại app.
>
> Mã nguồn trang quản trị mới nằm ở `admin-ui/`. Sau khi sửa, chạy `npm install && npm run build` trong thư mục đó (kết quả build được ghi vào `wwwroot/admin-app` và đã commit sẵn).

> Nếu trình duyệt cảnh báo chứng chỉ HTTPS, chạy `dotnet dev-certs https --trust` một lần rồi khởi động lại app.

---

## 6. Chạy unit test

Chạy toàn bộ test trong solution (từ thư mục gốc):

```bash
dotnet test SimplCommerce.sln
```

Chạy một project test, hoặc một test cụ thể:

```bash
dotnet test test/SimplCommerce.Module.Core.Tests
dotnet test test/SimplCommerce.Module.Core.Tests --filter "FullyQualifiedName~TenClass.TenMethod"
```

---

## 7. Lỗi thường gặp

| Lỗi | Cách xử lý |
|---|---|
| `A compatible .NET SDK was not found` / `Requested SDK version: 11.0.100` | Chưa cài .NET 11 SDK, xem mục 1. |
| `Your startup project 'SimplCommerce.WebHost' doesn't reference Microsoft.EntityFrameworkCore.Design` | Từ EF Core 11, package `Tools` không còn tự kéo theo `Design`. WebHost đã khai báo `Microsoft.EntityFrameworkCore.Design`; nếu vẫn gặp lỗi, chạy `dotnet restore` rồi build lại từ thư mục gốc. |
| `The entity type 'IdentityPasskeyData' requires a primary key` | Do Identity từ .NET 10 thêm bảng passkey. Đã xử lý bằng `Ignore` trong `CoreCustomModelBuilder`; nếu gặp lại, kiểm tra xem ai đó vừa bỏ hai dòng `Ignore` đó chưa. |
| `dotnet ef` báo lỗi lạ, không khớp phiên bản | `dotnet ef --version` phải là 11.x, xem mục 1. |
| `Cannot open database "SimplCommerce"` / `Login failed` | Kiểm tra lại connection string, container SQL Server đã chạy chưa (`docker ps`), mật khẩu `sa` đúng chưa. |
| `A network-related or instance-specific error` | SQL Server chưa lên hoặc chưa map cổng `1433`. Trên macOS phải dùng `localhost,1433` + `User Id/Password`, không dùng được `Trusted_Connection`. |
| `The certificate chain was issued by an authority that is not trusted` | Thêm `TrustServerCertificate=true` vào connection string. |
| Port `49206` đã bị chiếm | Chạy bằng port khác: `dotnet run --urls "http://localhost:5000"` |
| Sửa code ở module nhưng app không cập nhật | Build lại cả solution (`dotnet build` ở thư mục gốc), vì các module được copy vào WebHost khi build. |

---

## 8. Ghi chú về PostgreSQL / Docker

- Dự án nhắm tới Windows + SQL Server, nên các file Docker/Linux của upstream (`Dockerfile`, `Dockerfile-sqlite`, `docker-entrypoint.sh`, `simpl-build.sh`) đã được xoá. Chúng vẫn còn trong lịch sử git (commit `91ec5a1`) nếu cần lấy lại.
- Muốn chạy với PostgreSQL thì cần làm thủ công:
  1. Trong `src/SimplCommerce.WebHost/SimplCommerce.WebHost.csproj`, thay `Microsoft.EntityFrameworkCore.SqlServer` bằng `Npgsql.EntityFrameworkCore.PostgreSQL` (bản 11.x).
  2. Đổi `UseSqlServer` thành `UseNpgsql` trong `Program.cs` và `Extensions/ServiceCollectionExtensions.cs`.
  3. Thêm `AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);` ở đầu `Program.cs`.
  4. Xoá thư mục `Migrations`, rồi chạy `dotnet ef migrations add InitialSchema` và `dotnet ef database update`.
