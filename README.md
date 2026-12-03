# VibeCommerce

**English** · [Tiếng Việt](#tiếng-việt)

An online store you can run yourself: a shop for your customers and an admin site for you.
Comes with two ready-made looks: **Green Store** (fresh produce) and **Fashion Store** (clothing). Prices in VND.

## What's inside

| Part | What it is | Address on your computer |
|---|---|---|
| **Shop** | What customers see: products, cart, checkout | https://localhost:7100 |
| **Admin** | Where you manage products, orders, customers, content | https://localhost:7200 |
| **Store API** | Headless JSON API for your own storefront (Next.js, mobile app…), docs at `/docs` | https://localhost:7300 |
| **Database** | PostgreSQL, stores everything | runs in Docker |

## Try it on your computer

You need: [Docker Desktop](https://www.docker.com/products/docker-desktop/) and the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0).
Open a terminal in this folder and run, one line at a time:

```bash
docker run -d --name vibe-pg -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=vibecommerce -p 5432:5432 postgres:17
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Database=vibecommerce;Username=postgres;Password=postgres" --project src/Core/VibeCommerce.Migrations
dotnet run --project src/Core/VibeCommerce.Migrations
```

Then start the two sites, each in its own terminal:

```bash
dotnet run --project src/FrontStoreWeb/VibeCommerce.FrontStoreWeb
dotnet run --project src/BackOfficeApi/VibeCommerce.BackOfficeApi
```

1. Open the admin at https://localhost:7200 and sign in with **admin@vibecommerce.com** / **1qazZAQ!**
2. Go to **Hệ thống → Dữ liệu mẫu** and load the sample store.
3. Open the shop at https://localhost:7100.

Change the admin email and password before going live.

## Going live

The shop is meant to run on a Linux server (VPS). The step-by-step guide is in [RUN.md](RUN.md), section 7.
Ready-made server files are in the [`deploy/`](deploy) folder.

## Working with an AI assistant

[CLAUDE.md](CLAUDE.md) explains the project to AI coding assistants such as Claude Code.
Ask the assistant to read it first; it describes the structure, the rules, and the commands.

## Origin and license

Copyright 2026 Ngô Thanh Tùng (Tony Woo). VibeCommerce is a heavily modified version of an open-source
project released under the Apache License 2.0 and is distributed under the same license.
The original author's copyright is kept in [License.txt](License.txt).

---

## Tiếng Việt

[English](#vibecommerce) · **Tiếng Việt**

Phần mềm cửa hàng online bạn tự vận hành: một trang bán hàng cho khách và một trang quản trị cho bạn.
Có sẵn hai giao diện: **Green Store** (rau củ quả) và **Fashion Store** (thời trang). Giá tính bằng VND.

### Gồm những gì

| Phần | Là gì | Địa chỉ trên máy bạn |
|---|---|---|
| **Cửa hàng** | Khách xem sản phẩm, đặt hàng, thanh toán | https://localhost:7100 |
| **Trang quản trị** | Bạn quản lý sản phẩm, đơn hàng, khách hàng, nội dung | https://localhost:7200 |
| **API cửa hàng** | API JSON dạng headless cho giao diện riêng (Next.js, app di động…), tài liệu ở `/docs` | https://localhost:7300 |
| **Cơ sở dữ liệu** | PostgreSQL, lưu toàn bộ dữ liệu | chạy bằng Docker |

### Chạy thử trên máy

Cần cài: [Docker Desktop](https://www.docker.com/products/docker-desktop/) và [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0).
Mở terminal ở thư mục này, chạy lần lượt từng dòng:

```bash
docker run -d --name vibe-pg -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=vibecommerce -p 5432:5432 postgres:17
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Database=vibecommerce;Username=postgres;Password=postgres" --project src/Core/VibeCommerce.Migrations
dotnet run --project src/Core/VibeCommerce.Migrations
```

Sau đó mở hai terminal, mỗi cái chạy một trang:

```bash
dotnet run --project src/FrontStoreWeb/VibeCommerce.FrontStoreWeb
dotnet run --project src/BackOfficeApi/VibeCommerce.BackOfficeApi
```

1. Mở trang quản trị https://localhost:7200, đăng nhập bằng **admin@vibecommerce.com** / **1qazZAQ!**
2. Vào **Hệ thống → Dữ liệu mẫu** và nạp cửa hàng mẫu.
3. Mở cửa hàng https://localhost:7100.

Nhớ đổi email và mật khẩu admin trước khi chạy thật.

### Đưa lên mạng

Cửa hàng được thiết kế để chạy trên máy chủ Linux (VPS). Hướng dẫn từng bước ở [RUN.md](RUN.md), mục 7.
Các file cấu hình máy chủ có sẵn trong thư mục [`deploy/`](deploy).

### Làm việc cùng trợ lý AI

File [CLAUDE.md](CLAUDE.md) giới thiệu dự án cho các trợ lý lập trình AI như Claude Code.
Hãy bảo trợ lý đọc file này trước: trong đó có cấu trúc, quy ước và các lệnh cần dùng.

### Nguồn gốc và giấy phép

Bản quyền 2026 Ngô Thanh Tùng (Tony Woo). VibeCommerce được phát triển và sửa đổi nhiều từ một dự án
mã nguồn mở theo giấy phép Apache 2.0, và được phân phối theo cùng giấy phép đó.
Bản quyền của tác giả gốc được giữ trong [License.txt](License.txt).
