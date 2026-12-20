# Tasks

## 1. Nền tảng: kind, quyền dùng chung, host POS rỗng

- [x] 1.1 Thêm `ModuleKind.FrontStorePosApi`. `AccountTypes.AcceptedBy/DefaultFor` cho kind này trả về Staff. Cập nhật `ModuleLoader` nếu cần. Kiểm tra: test đơn vị của `CanBeLoadedBy` (kind mới chỉ nạp vào host cùng kind; FrontStore và BackOffice bị từ chối ở host POS) và của `AccountTypes` đều pass.
- [x] 1.2 Chuyển phần đọc quyền (`IPermissionService` đọc role claims, cache `vibe:role-permissions`, xoá cache khi có thông báo `permissions`) từ Core.BackOffice xuống `Module.Core`. Chuyển `PermissionPolicyProvider`/`PermissionHandler` cùng vào `Module.Core` (`AddVibePermissions()`). Phần sửa quyền và chống leo quyền ở lại Core.BackOffice. Kiểm tra: `dotnet test` cho Core.BackOffice và ArchitectureTests (`PermissionTests`) pass; đăng nhập admin vẫn thấy đúng menu theo quyền.
- [x] 1.3 Tạo host `src/FrontStorePosApi/VibeCommerce.FrontStorePosApi`:
  - `AddVibeCommerce(ModuleKind.FrontStorePosApi)`, bearer scheme (access 15 phút, refresh 12 giờ);
  - rate limiter (toàn cục, `PosRateLimits.Auth`, `PosRateLimits.Pair`), ProblemDetails, OpenAPI + Scalar `/docs`;
  - `modules.json` liệt kê mọi module core định hình DB;
  - `launchSettings` cổng https 7400, `appsettings.Development.json` (`Storage`, `DataProtection`);
  - `FrontStorePosApi.slnf`, và `dotnet sln add` vào solution folder `FrontStorePosApi`.

  Kiểm tra: `dotnet build FrontStorePosApi.slnf` sạch; `GET /pos/v1/health` trả 200 khi chạy host.
- [x] 1.4 Tạo module `Core.FrontStorePosApi` (`module.json` kind FrontStorePosApi) với `PosApiControllerBase` (route `pos/v1`, `[ApiController]`, `Failure(code, message)` → 422 ProblemDetails). Kiểm tra: host nạp module, và `/openapi/v1.json` có tiền tố `pos/v1`.
- [x] 1.5 ArchitectureTests cho kind mới:
  - không entity hay `ICustomModelBuilder`;
  - chỉ `ControllerBase`, controller không nhận repository hay DbContext;
  - không tham chiếu module BackOffice, BackOfficeApi, FrontStore, FrontStoreWeb hay FrontStoreApi;
  - `modules.json` của host POS đủ module core định hình DB;
  - mọi action POS khai báo `[Authorize]`, `[RequirePermission]` hoặc `[AllowAnonymous]`, và chỉ ghép thiết bị, health và đăng nhập là anonymous.

  Kiểm tra: `dotnet test test/VibeCommerce.ArchitectureTests` pass. Cố tình thêm một tham chiếu sai thì test fail.

## 2. Module core `Module.Pos` và thay đổi ở Orders

- [x] 2.1 Tạo `src/Core/Modules/VibeCommerce.Module.Pos`:
  - các entity `PosRegister`, `PosDevice`, `PosPairingCode`, `PosShift`, `PosCashMovement`, `PosSale` theo design §3;
  - `PosCustomModelBuilder`: unique `Code` không phân biệt hoa thường; một ca Open mỗi máy; unique (`RegisterId`, `ClientSaleId`); unique `OrderId`; FK Restrict;
  - `PosPermissionProvider` (`pos.view`, `pos.manage`, `pos.sell`);
  - thêm module vào `modules.json` của cả 4 host và vào `MigrationVibeDbContextFactory`.

  Kiểm tra: `dotnet build VibeCommerce.sln` sạch; ArchitectureTests pass.
- [x] 2.2 `Order` thêm `SalesChannel` (Online = 1 mặc định, Pos = 2) và `StockWarehouseId` (FK warehouses, Restrict, có index). Tạo migration `AddPos` gồm bảng POS + hai cột này. Kiểm tra: `dotnet ef migrations has-pending-model-changes` báo không còn thay đổi; migrator chạy được trên DB dev; các đơn cũ có `SalesChannel = 1`.
- [x] 2.3 `OrderService.CreateOrder`:
  - chỉ mở transaction khi chưa có;
  - thêm `OrderCreateOptions` (`SalesChannel`, `StockWarehouseId`, `AttachAffiliate`, `InStoreShipping`) cho overload có địa chỉ;
  - bỏ kiểm `Product.StockQuantity` tổng khi có kho chỉ định.

  Kiểm tra: test Orders hiện có pass. Test mới: đơn tạo trong transaction ngoài rồi rollback thì không còn đơn và checkout chưa bị claim; `AttachAffiliate = false` thì không gắn cộng tác viên; `InStoreShipping` thì phí 0, `ShippingMethod = "InStore"`.
- [x] 2.4 `OrderStockService.Reserve` khi `StockWarehouseId` có giá trị: chỉ giữ ở kho đó, cả thành phần combo; thiếu hàng thì fail với số còn lại. Kiểm tra: test với hai kho (kho ưu tiên cao có hàng, kho chỉ định thiếu thì fail; kho chỉ định đủ thì movement ở kho đó); backflush khi chuyển Complete xuất từ đúng kho.
- [x] 2.5 Email đơn hàng, trả hàng và thẻ quà tặng bỏ qua tài khoản không có `Email`. Kiểm tra: test `IOrderEmailService` với khách `Email = null` không gọi email sender.
- [x] 2.6 Seed (migrator):
  - tài khoản "Khách lẻ": Customer, vai trò guest, `IsActive = false`, `UserName = walk-in@pos.invalid`;
  - các setting ẩn `Pos.*`, kể cả `Pos.WalkInCustomerId`;
  - chuỗi vi-VN cho các khoá mới.

  Kiểm tra: chạy migrator hai lần không tạo trùng; `LocalizationTests` pass; "Khách lẻ" không hiện trong `api/customers/grid`.
- [x] 2.7 `VietQrPayload.Build` (EMVCo/NAPAS, CRC16-CCITT, nội dung bỏ dấu, chỉ `[A-Z0-9 ]`, ≤ 25 ký tự) và JSON danh sách ngân hàng nhúng. Kiểm tra: test đối chiếu chuỗi mẫu của NAPAS (CRC đúng), cắt nội dung, bỏ dấu tên "Nguyễn Văn A" → `NGUYEN VAN A`.

## 3. Máy bán hàng, thiết bị và đăng nhập thu ngân

- [x] 3.1 `IPosRegisterService` (core) với các luật của spec "Quản lý máy bán hàng" (mã trùng, kho tắt hoặc thuộc người bán, ngừng dùng khi còn ca mở, xoá khi đã có đơn/ca). Tạo mã ghép (8 ký tự không có ký tự dễ nhầm, băm, 10 phút, mã mới làm mã cũ mất hiệu lực), thu hồi thiết bị. Kiểm tra: test đơn vị cho từng scenario của spec.
- [x] 3.2 `POST pos/v1/devices/pair` (anonymous, `PosRateLimits.Pair`) trả `deviceId` + `secret` một lần, chỉ lưu băm. `PosDeviceMiddleware` kiểm header `X-Pos-Device` bằng so sánh thời gian hằng, đặt `IPosContext`, cập nhật `LastSeenOn` tối đa mỗi phút một lần. Thiếu, sai hoặc đã thu hồi thì 401 `device-not-paired`. Kiểm tra: test tích hợp (WebApplicationFactory) cho ghép đúng/sai/hết hạn/dùng lại, request sau khi thu hồi bị 401, và lần ghép thứ 6 trong một phút bị 429.
- [x] 3.3 `POST pos/v1/auth/login`, `auth/login-2fa`, `auth/refresh`, `auth/logout`:
  - chỉ Staff đang hoạt động có `pos.sell`;
  - loại tài khoản khác nhận lỗi giống sai mật khẩu;
  - lockout;
  - token mang claim `vibe:pos-device`, middleware từ chối token dùng ở thiết bị khác;
  - refresh kiểm lại stamp, trạng thái tài khoản và `pos.sell`.

  Kiểm tra: test tích hợp cho từng scenario của "Thu ngân đăng nhập vào máy bán hàng", gồm gỡ `pos.sell` thì refresh bị từ chối.
- [x] 3.4 Fallback policy của host POS: đã đăng nhập + `vibe:account = staff` + `pos.sell`, và audit log cho đăng nhập POS (`auth.pos.*`). Kiểm tra: endpoint không khai báo gì vẫn bị 401/403 khi thiếu token hoặc quyền; nhật ký thao tác có dòng đăng nhập POS.
- [x] 3.5 Admin: `Pos.BackOffice` (`IPosRegisterAdminService`) + `Pos.BackOfficeApi` (`api/pos-registers`: grid, CRUD, `{id}/pairing-code`, `{id}/devices`, `DELETE devices/{id}`), quyền `pos.view`/`pos.manage`. Cấu hình `PosApi:PublicUrl` ở BackOfficeApi. Kiểm tra: `PermissionTests` pass; gọi bằng Postman CLI hoặc `.http` với tài khoản không có `pos.manage` thì nhận 403.
- [x] 3.6 BackOfficeWeb: thư mục nav "Bán hàng > Bán tại quầy", trang `/pos-registers` + dialog `:id` (kho, thiết bị, `LastSeenOn`, thu hồi có `ConfirmAction`, mã ghép kèm địa chỉ máy chủ và đồng hồ hết hạn), chuỗi `en.json`. Kiểm tra: `npx tsc -b`, `npm run lint`, `npm run build` sạch; trên trình duyệt tạo máy, lấy mã và thu hồi thiết bị chạy đúng.

## 4. Ca bán hàng

- [x] 4.1 `IPosShiftService` (core):
  - mở ca: một ca mỗi máy, ca thuộc thu ngân;
  - thu/chi/mở két: chỉ thêm, lý do bắt buộc với thu/chi;
  - đóng ca: tính tiền dự kiến từ dữ liệu, chênh lệch khác 0 thì bắt buộc ghi chú, chặn khi còn đơn VietQR chờ thanh toán;
  - báo cáo ca.

  Kiểm tra: test đơn vị cho mọi scenario của spec `pos-shifts`, gồm ví dụ 1.000.000 + 2.350.000 − 50.000 = 3.300.000.
- [x] 4.2 API POS: `GET pos/v1/shifts/current`, `POST shifts` (mở), `POST shifts/current/cash-movements`, `POST shifts/current/drawer-opened`, `POST shifts/current/close`, `GET shifts/{id}/report`. Kiểm tra: test tích hợp mở → thu/chi → đóng; thu ngân B không bán được khi ca của A đang mở (`pos-shift-not-open`).
- [x] 4.3 Admin: `api/pos-shifts` (grid lọc theo máy, thu ngân, ngày, `difference`; `{id}` báo cáo; `{id}/close` đóng hộ với `pos.manage`) và trang `/pos-shifts` + dialog báo cáo. Kiểm tra: build BackOfficeWeb sạch; lọc "Có chênh lệch" chỉ ra ca lệch; đóng hộ xong máy mở được ca mới.

## 5. Bán hàng và thanh toán

- [x] 5.1 `IPosCatalogService`: tra mã (GTIN đúng, rồi SKU không phân biệt hoa thường; cha có biến thể thì trả danh sách biến thể; loại sản phẩm của người bán và thẻ quà tặng) và danh mục toàn bộ/phần thay đổi (`since`, `afterId`, `removedIds`, kể cả sản phẩm có biến động kho tại kho của máy). API `GET pos/v1/products/lookup?code=` và `GET pos/v1/catalog`. Kiểm tra: test cho các scenario "Tra sản phẩm theo mã" và "Đồng bộ phần thay đổi".
- [x] 5.2 `IPosCustomerService`: tìm theo điện thoại (tài khoản và sổ địa chỉ), email, tên (`WhereContainsText`), chỉ Customer không thuộc vai trò guest, tối đa 20 kết quả; tạo nhanh (email tuỳ chọn, `pos-{guid}@pos.invalid`, kiểm trùng email). API `GET pos/v1/customers?q=`, `POST pos/v1/customers`. Kiểm tra: test cho các scenario khách của spec `pos-sales`.
- [x] 5.3 `IPosSaleService.Quote`: checkout tạm từ các dòng với địa chỉ kho, thuế, khuyến mãi tự động và mã giảm giá, phí ship 0, thiếu hàng tại kho của máy; không ghi gì vào DB. API `POST pos/v1/sales/quote`. Kiểm tra: test "Khuyến mãi tự động", "Mã giảm giá không dùng được", "Thiếu hàng ở kho của máy"; số bảng không đổi sau khi gọi.
- [x] 5.4 `IPosSaleService.Sell` tiền mặt theo design §4 (một transaction, `OrderCreateOptions`, `PosSale`, `Payment` PosCash, Complete → backflush), với idempotency qua `RequestHash` + unique index. API `POST pos/v1/sales`. Kiểm tra: test tích hợp với PostgreSQL:
  - kho của máy giảm đúng và kho khác không đổi;
  - gửi lại cùng `clientSaleId` trả cùng đơn và chỉ trừ kho một lần;
  - hai request song song cùng mã chỉ tạo một đơn;
  - cùng mã khác giỏ trả `pos-sale-id-conflict`;
  - khách đưa thiếu trả `pos-cash-insufficient`;
  - hết hàng trả `pos-out-of-stock`;
  - khách có tài khoản được cộng điểm, khách lẻ thì không;
  - đơn không gắn cộng tác viên.
- [x] 5.5 VietQR: `Sell` với phương thức chuyển khoản (đơn PendingPayment, giữ hàng ở kho của máy, trả payload), `POST pos/v1/sales/{orderId}/confirm-transfer` (claim có điều kiện, mã giao dịch), `POST sales/{orderId}/cancel-transfer`, ẩn phương thức khi chưa cài tài khoản. Kiểm tra: test cho các scenario của spec `pos-payments`, gồm xác nhận hai lần chỉ có một khoản và huỷ thì trả hàng giữ.
- [x] 5.6 Dữ liệu hoá đơn (`GET pos/v1/sales/{orderId}/receipt?reprint=`, giờ theo `ToStoreTime`, tăng `PrintCount`). Chỉ trả đơn của máy đó, đơn khác thì 404. Kiểm tra: test in lại có cờ "Bản in lại"; máy `Q2` đọc đơn của `Q1` thì nhận 404.
- [x] 5.7 Cài đặt POS: `api/pos/settings` (GET/PUT, `pos.manage`, tên tài khoản bỏ dấu và viết hoa, chọn ngân hàng từ danh sách) và trang `/pos-settings`. Kiểm tra: đổi số tài khoản thì mã QR kế tiếp ở host POS dùng số mới mà không khởi động lại (thông báo `settings`).
- [x] 5.8 Admin đơn hàng: bộ lọc `?channel=pos|online` trong `api/orders/grid` và `FilterBar`, nhãn "Tại quầy" cho `InStore`/`PosCash`/`PosVietQr`, mục "Bán tại quầy" trong chi tiết đơn. Kiểm tra: build BackOfficeWeb sạch; đơn tạo ở 5.4 hiện khi lọc kênh "Tại quầy".
- [x] 5.9 Collection Postman cho `pos/v1` (ghép → đăng nhập → mở ca → quote → bán tiền mặt → VietQR xác nhận và huỷ → đóng ca), có test assertions. Kiểm tra: `postman collection run` chạy hết với host dev.

## 6. Ứng dụng desktop: khung, ghép máy, đăng nhập

- [x] 6.1 Tạo `src/FrontStorePos`:
  - Tauri 2 + Vite + React 19 + TypeScript, Tailwind 4;
  - shadcn `base-nova` cài bằng CLI (Inter, `--text-sm` 13px như BackOfficeWeb);
  - TanStack Query, zustand, i18n `t()` + `src/locales/en.json` + script kiểm chuỗi thiếu;
  - oxlint;
  - plugin `store`, `window-state`, `updater`, `opener` (không dùng `http`, xem 6.2); `.gitignore` cho `src-tauri/target`.

  Kiểm tra: `npm run tauri dev` mở cửa sổ trên macOS; `npm run build`, `npm run lint`, `npm run typecheck` sạch.
- [x] 6.2 Lớp Rust:
  - lệnh `device_secret_get/set/clear` (crate `keyring`);
  - gắn header `X-Pos-Device` cho request tới máy chủ đã ghép;
  - lệnh `pos_request` chỉ gọi đường dẫn `/pos/v1/` của máy chủ đó (thay cho scope của `plugin-http`, xem design); chỉ https, trừ localhost.

  Kiểm tra: test Rust (`cargo test`) cho kiểm địa chỉ; từ devtools của webview, fetch tới host khác bị chặn.
- [x] 6.3 Màn hình ghép máy và đăng nhập thu ngân (kèm bước 2FA), quản lý token (làm mới trước khi hết hạn; 401 `device-not-paired` thì xoá khoá và quay về ghép máy), màn hình ca (mở ca, nhắc ca của người khác đang mở). Kiểm tra: chạy với host dev: ghép, đăng nhập, mở ca, thu hồi ở admin thì app quay về màn hình ghép.

## 7. Ứng dụng desktop: bán hàng

- [x] 7.1 Danh mục trên máy: Dexie (index `gtin`, `skuLower`), tải toàn bộ khi mở ca, tải phần thay đổi mỗi 5 phút, ghi mốc `serverTime`. Kiểm tra: test Vitest cho phần gộp thay đổi (sửa, gỡ, thêm); trên app, sửa giá ở admin thì sau lần đồng bộ app thấy giá mới.
- [x] 7.2 Bắt mã quét (≥ 6 ký tự, < 35 ms mỗi phím, Enter; bỏ qua khi đang gõ ô khác; ngưỡng chỉnh được), tra IndexedDB rồi server, âm báo lỗi, quét lại thì tăng số lượng. Kiểm tra: test Vitest cho bộ phân biệt quét và gõ; thử với máy quét thật hoặc giả lập phím nhanh.
- [x] 7.3 Màn hình bán: giỏ lưu trong IndexedDB, chọn biến thể, khách (tìm hoặc tạo nhanh), mã giảm giá, `Quote` debounce, hiện tổng của server, phím tắt (F2/F4/F8/F9/F10/Esc/Ctrl+Delete), vùng bấm ≥ 44 px. Kiểm tra: tắt app giữa chừng rồi mở lại thì giỏ còn nguyên; tổng hiển thị khớp đơn tạo ra.
- [x] 7.4 Thanh toán tiền mặt (mệnh giá gợi ý, tiền thối) và VietQR (vẽ QR bằng npm `qrcode`, "Đã nhận tiền" kèm mã giao dịch, "Huỷ chuyển khoản" giữ giỏ). Lệnh bán chờ được lưu với `clientSaleId`, timeout 20 giây chuyển sang "Đang xác nhận", có mạng thì gửi lại. Kiểm tra: ngắt mạng ngay sau khi bấm thanh toán rồi nối lại thì chỉ có một đơn và hoá đơn in một lần.
- [x] 7.5 Trạng thái mạng: ping `health` mỗi 10 giây + `onlineManager`, banner "Mất kết nối", khoá thanh toán. Kiểm tra: tắt host thì banner hiện và nút thanh toán khoá, vẫn quét được hàng có trong danh mục; bật lại thì `Quote` chạy và nút mở.
- [x] 7.6 Thu/chi, "Mở két", đóng ca (nhập tiền đếm, ghi chú khi lệch, in báo cáo ca), danh sách đơn trong ca với "In lại". Kiểm tra: số trên báo cáo in khớp `GET shifts/{id}/report` và trang admin.

## 8. Ứng dụng desktop: phần cứng và màn hình khách

- [x] 8.1 Plugin Rust `tauri-plugin-vibe-printer`:
  - `list_printers`, `print_raster` (`GS v 0` + `GS V`), `open_drawer` (`ESC p`, chân chọn được), `test_print`;
  - truyền qua TCP 9100 và hàng in RAW (Windows `WritePrinter`, macOS/Linux `lp -o raw`).

  Kiểm tra: `cargo test` cho phần ghép byte ESC/POS (ảnh 1-bit → `GS v 0` đúng kích thước); in thử ra máy in mạng hoặc trình giả lập ESC/POS.
- [x] 8.2 Dựng hoá đơn và báo cáo ca thành canvas 384/576 điểm (dấu tiếng Việt, logo, QR tra cứu), chuyển sang 1-bit; trang cài đặt máy in (khổ, đường truyền, in thử). In lỗi thì đơn vẫn giữ và có nút "In lại". Kiểm tra: in hoá đơn tiền mặt có dấu đúng và két mở; rút cáp máy in thì app báo lỗi nhưng đơn vẫn tồn tại.
- [x] 8.3 Cửa sổ `customer` (WebviewWindow toàn màn hình trên màn hình được chọn, `window-state`), trạng thái `idle | cart | qr | thanks` qua `emitTo`; chỉ một màn hình thì không mở và QR hiện ở màn hình chính. Kiểm tra: với hai màn hình, giỏ, QR và lời cảm ơn kèm tiền thối hiện đúng khi bán; tắt tính năng thì cửa sổ đóng.

## 9. Phát hành, triển khai, tài liệu

- [x] 9.1 `deploy/publish.sh` thêm artifact `posapi`; thêm `deploy/systemd/vibecommerce-posapi.service` (cổng 5400), site Caddy `pos.example.vn` (`/pos/v1/*` và `/releases/*`), `vibecommerce.env.example` (`PosApi__*`). Kiểm tra: `./deploy/publish.sh /tmp/vc-artifacts` tạo đủ 5 thư mục; `caddy validate --config deploy/Caddyfile` sạch.
- [x] 9.2 GitHub Actions `pos-release.yml` (matrix Windows / macOS arm64 + x64 / Ubuntu 22.04, `tauri-action`, ký updater bằng secret, tạo `latest.json`); bản chưa ký chạy được khi thiếu chứng chỉ. App kiểm cập nhật khi khởi động và sau khi đóng ca, nhưng không khi giỏ có hàng hoặc còn lệnh chờ. Kiểm tra: workflow chạy trên một tag thử tạo đủ bản cài; app bản cũ nhận và cài bản mới; gói sửa chữ ký bị từ chối.
- [x] 9.3 Tài liệu: `RUN.md` (chạy host POS dev cổng 7400, chạy app `npm run tauri dev`, ghép máy, cài máy in, triển khai, phát hành); `CLAUDE.md` (kind FrontStorePosApi, host, module Pos, xác thực thiết bị + thu ngân, `SalesChannel`/`StockWarehouseId`, khách lẻ, VietQR, ứng dụng `src/FrontStorePos`); `src/FrontStorePos/README.md`. Kiểm tra: làm theo `RUN.md` từ máy sạch chạy được host, app và một lần bán.

## 10. Kiểm tra tích hợp

- [x] 10.1 Chạy `dotnet build VibeCommerce.sln`, `dotnet test VibeCommerce.sln`, `dotnet ef migrations has-pending-model-changes`, và build/lint của BackOfficeWeb và FrontStorePos. Kiểm tra: tất cả sạch.
- [ ] 10.2 Kịch bản đầu cuối trên Windows và macOS với host dev: ghép máy → đăng nhập (có 2FA) → mở ca → quét 3 sản phẩm (có combo, có khuyến mãi) → tiền mặt → in và mở két → VietQR (quét bằng app ngân hàng để kiểm người nhận, số tiền, nội dung) → xác nhận → huỷ một chuyển khoản → chi tiền → đóng ca có lệch. Kiểm tra: đơn, sổ kho (đúng kho của máy), điểm thưởng, báo cáo ca và trang admin khớp nhau; đơn online trên storefront vẫn giữ và xuất kho theo ưu tiên như trước.

## Workflow follow-up

- Trả lời các Open Questions của design.md (chứng chỉ ký, mẫu máy in, tên miền) trước khi phát hành bản chính thức.
- Archive change sau khi review xong.
