# Proposal

## Why

VibeCommerce chỉ bán qua web: storefront theme, Store API cho Next.js, và form "Tạo đơn hàng" trong trang quản trị (đơn giao hàng, thanh toán khi nhận). Cửa hàng có quầy thì phải bán bằng một phần mềm POS khác rồi nhập lại đơn và tồn kho bằng tay, nên tồn kho, khuyến mãi và báo cáo lệch với web. Cần một máy bán hàng chạy trên Windows, macOS và Linux, dùng chung đơn hàng, giá, khuyến mãi và sổ kho với cửa hàng online.

## What Changes

- **Ứng dụng desktop mới `src/FrontStorePos`** (Tauri 2 + React 19, cùng bộ shadcn/ui, TanStack Query, i18n như BackOfficeWeb). Màn hình bán hàng: quét mã vạch, giỏ hàng tại quầy, chọn khách, mã giảm giá, thanh toán tiền mặt hoặc chuyển khoản VietQR, in hoá đơn, mở két. Có cửa sổ thứ hai cho khách xem giỏ, tổng tiền và mã QR. Bản cài cho Windows, macOS và Linux có cập nhật tự động (gói được ký).
- **Host API mới `VibeCommerce.FrontStorePosApi`** (`pos/v1`) và module kind mới **`FrontStorePosApi`**. Host chỉ nhận tài khoản **nhân viên** (Staff), đăng nhập bằng bearer token, có giới hạn tần suất riêng và được triển khai riêng. Máy POS không bao giờ cầm cookie của trang quản trị.
- **Máy bán hàng (register) và ghép thiết bị**:
  - Trang quản trị tạo máy bán hàng và gắn nó với một kho.
  - Mã ghép một lần (hết hạn sau vài phút) gắn một máy tính vào máy bán hàng đó. Mỗi request đều mang khoá của thiết bị.
  - Admin thu hồi được thiết bị bất cứ lúc nào.
- **Thu ngân đăng nhập** bằng email và mật khẩu nhân viên, có 2FA nếu tài khoản đã bật. Cần quyền mới `pos.sell`.
- **Ca bán hàng**:
  - Mở ca với tiền đầu ca; thu/chi tiền mặt trong ca kèm lý do.
  - Đóng ca bằng tiền đếm thực tế. Hệ thống tính tiền dự kiến và chênh lệch.
  - Báo cáo ca theo phương thức thanh toán, in được ra máy in hoá đơn.
- **Đơn bán tại quầy**:
  - Server tính toàn bộ giá, thuế, khuyến mãi tự động và mã giảm giá, bằng đúng bộ máy checkout/`OrderService` của web.
  - Đơn ghi kênh bán (`SalesChannel = Pos`), máy, ca và thu ngân.
  - Hàng được giữ và xuất từ **kho của máy bán hàng**, không theo thứ tự ưu tiên kho như đơn online.
  - Mỗi lần bán có mã idempotency, nên gửi lại sau khi rớt mạng không tạo đơn thứ hai.
- **Khách hàng tại quầy**: mặc định là "Khách lẻ" (tài khoản hệ thống, không tích điểm, không nhận email). Thu ngân có thể tìm khách theo số điện thoại, email hoặc tên, hoặc tạo nhanh khách mới để đơn được tích điểm thưởng.
- **Thanh toán**:
  - Tiền mặt: nhập tiền khách đưa, tính tiền thối, mở két.
  - VietQR: server tạo chuỗi QR chuẩn NAPAS/EMVCo từ tài khoản ngân hàng trong cài đặt, nội dung chuyển khoản chứa số đơn. Thu ngân bấm "Đã nhận tiền" sau khi tự kiểm tra; không đối soát ngân hàng tự động.
- **Mạng chập chờn**:
  - Danh mục sản phẩm, giá và mã vạch được lưu tạm trên máy để tra cứu nhanh, đồng bộ theo phần thay đổi.
  - Khi mất mạng vẫn quét và lập giỏ được, nhưng **không thanh toán được**. Đơn chỉ hình thành trên server.
- **Phần cứng** qua plugin Rust của Tauri:
  - Máy in hoá đơn ESC/POS khổ 58/80 mm, qua mạng LAN (cổng 9100) hoặc hàng in của hệ điều hành (USB).
  - Hoá đơn in dạng ảnh raster, nên đủ dấu tiếng Việt, logo và QR.
  - Két tiền mở qua máy in.
  - Máy quét mã vạch kiểu bàn phím, tra GTIN rồi SKU.
- **Trang quản trị**: thư mục "Bán hàng > Bán tại quầy" gồm máy bán hàng (ghép/thu hồi thiết bị), ca bán hàng (báo cáo, chênh lệch) và cài đặt POS (VietQR, đầu/cuối hoá đơn, khách lẻ). Danh sách đơn hàng có bộ lọc kênh bán. Quyền mới: `pos.view`, `pos.manage`, `pos.sell`.
- **Triển khai**: `deploy/publish.sh` thêm artifact `posapi`, thêm một unit systemd và một site Caddy. `RUN.md` thêm hướng dẫn. Thêm solution filter `FrontStorePosApi.slnf`.

Ngoài phạm vi v1:
- Bán khi mất mạng (đơn lập trên máy rồi đồng bộ sau).
- Trả hàng và huỷ hoá đơn đã thanh toán tại quầy: vẫn làm qua trang quản trị (yêu cầu trả hàng).
- Chia một hoá đơn cho nhiều phương thức thanh toán.
- Tiêu điểm thưởng và thẻ quà tặng tại quầy; bán sản phẩm thẻ quà tặng tại quầy.
- Đổi thu ngân bằng mã PIN giữa ca.
- Cân điện tử, máy POS cầm tay, đối soát ngân hàng tự động (webhook/API ngân hàng).
- Chỉ định thu ngân được dùng máy nào.

## Capabilities

### New Capabilities
- `pos-registers`: máy bán hàng gắn với kho, ghép và thu hồi thiết bị, thu ngân đăng nhập vào host POS (chỉ nhân viên có `pos.sell`).
- `pos-shifts`: ca bán hàng của một máy: mở ca, thu/chi tiền mặt, đóng ca với tiền đếm thực tế, báo cáo ca.
- `pos-sales`: lập đơn tại quầy, gồm tra sản phẩm theo mã vạch, khách lẻ hoặc khách có tài khoản, server tính giá và khuyến mãi, xuất kho từ kho của máy, gửi lại an toàn khi rớt mạng, dữ liệu hoá đơn.
- `pos-payments`: thanh toán tại quầy bằng tiền mặt (tiền thối) và VietQR (chuỗi QR, xác nhận tay, huỷ khi khách không trả).
- `pos-desktop-client`: ứng dụng desktop đa nền tảng: bộ nhớ đệm danh mục và hành vi khi mất mạng, máy in hoá đơn và két tiền, máy quét, màn hình phụ cho khách, cập nhật tự động.

### Modified Capabilities
<!-- Chưa có spec nào trong openspec/specs/. -->

## Impact

- **Infrastructure / Hosting**:
  - `ModuleKind` thêm `FrontStorePosApi` và `CanBeLoadedBy` được cập nhật.
  - `AccountTypes.AcceptedBy/DefaultFor` cho host mới nhận Staff.
  - `ModuleLoader`, `GlobalConfiguration.HostKind`.
- **Module core mới `Module.Pos`**: các entity máy bán hàng, thiết bị, ca, thu/chi tiền và thông tin đơn POS; các service bán hàng, ca và VietQR. Kèm migration mới.
- **Module.Orders**:
  - `Order` thêm `SalesChannel` và kho chỉ định cho việc giữ hàng.
  - `OrderStockService.Reserve` tôn trọng kho chỉ định.
  - Đơn POS không gắn cộng tác viên và không gửi email cho "Khách lẻ".
- **Module.Core**: seed tài khoản "Khách lẻ".
- **Module mới theo từng lớp**:
  - `Pos.BackOffice` + `Pos.BackOfficeApi` (`api/pos-registers`, `api/pos-shifts`, `api/pos/settings`);
  - `Core.FrontStorePosApi` (controller gốc, xác thực thiết bị và thu ngân);
  - `Pos.FrontStorePosApi` (danh mục, bán hàng, ca).
- **BackOfficeWeb**: các trang POS, bộ lọc kênh bán trong danh sách đơn hàng, các chuỗi i18n.
- **Ứng dụng mới `src/FrontStorePos`**:
  - Tauri 2 với các plugin `updater`, `window-state`, `store`, `opener`; gọi API qua lệnh Rust (reqwest) để khoá thiết bị không ra khỏi Rust;
  - plugin Rust riêng cho in ESC/POS;
  - npm `qrcode`, `dexie`.
- **ArchitectureTests**: luật cho kind mới (không entity, chỉ `ControllerBase`, không tham chiếu module host khác); `modules.json` của host mới liệt kê đủ module core định hình DB; mọi action POS khai báo quyền.
- **Triển khai**: `deploy/publish.sh`, `deploy/systemd/vibecommerce-posapi.service`, `deploy/Caddyfile`, `RUN.md`, `CLAUDE.md`. Thêm quy trình CI ký và phát hành bản cài desktop.
