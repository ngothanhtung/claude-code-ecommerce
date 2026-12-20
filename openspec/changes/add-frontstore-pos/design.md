# Design

## Context

- **Kind và host.** `ModuleKind` (`Infrastructure/Modules/ModuleInfo.cs`) có 7 kind. `CanBeLoadedBy` cho mọi host nạp Core; FrontStore chỉ vào hai host storefront; BackOffice chỉ vào BackOfficeApi; mọi kind khác chỉ vào host cùng kind. `AccountTypes.AcceptedBy/DefaultFor` (`Module.Core/Models/AccountType.cs`) quyết định host nào nhận loại tài khoản nào. `VibeSignInManager` từ chối mọi loại khác trên mọi đường đăng nhập.
- **Bearer token.** FrontStoreApi dùng Identity bearer token (`AddBearerToken`, access 1 giờ, refresh 30 ngày), rate limiter theo IP, ProblemDetails, OpenAPI + Scalar. Host POS mới lấy đúng mẫu này.
- **Quyền.** Phần đọc quyền (`IPermissionService`, `PermissionHandler`, `PermissionPolicyProvider`) nằm trong Core.BackOffice (kind BackOffice), nên host POS hiện không nạp được. Cache quyền được xoá qua `pg_notify` kênh `permissions` (`Hosting/ChangeNotifications.cs`).
- **Đơn do nhân viên tạo.** Hiện chỉ có `AdminCheckoutService` (Orders.BackOffice): tạo checkout cho một khách Customer, tính thuế và phí ship, rồi `OrderService.CreateOrder(..., "CoD")`.
- **`OrderService.CreateOrder`:**
  - kiểm tồn bằng `Product.StockQuantity` (tổng mọi kho);
  - tự mở transaction (`_orderRepository.BeginTransaction()`) và claim checkout bằng UPDATE có điều kiện;
  - gắn cộng tác viên từ `AffiliateForOrder(checkout.Customer)`;
  - kiểm phương thức giao qua `ValidateShippingMethod`.
- **Sự kiện sau khi tạo đơn.** `AfterOrderCreatedSendEmailHanlder` gửi email cho `Order.Customer`. `OrderStockHandler` giữ hàng theo `Priority` của kho. Đơn chuyển sang Shipped/Complete mà chưa có vận đơn thì được backflush (xuất kho, dùng phần đang giữ trước).
- **Model hiện có.**
  - `Order`: không có kênh bán. `ShippingAddressId`/`BillingAddressId` bắt buộc (`OrderAddress`).
  - `Payment`: `OrderId`, `Amount`, `PaymentMethod` (chuỗi), `GatewayTransactionId`, `Status`.
  - `Warehouse`: có `AddressId`, `IsActive`, `VendorId`.
  - `Product`: có `Sku`, `Gtin`, `VendorId`.
- **Triển khai.** `deploy/publish.sh` build 4 artifact. Mỗi host chạy một unit systemd sau Caddy (`deploy/Caddyfile`). Mọi host dùng chung `VibeDbContext` và user-secrets `vibecommerce-dev`.

## Goals / Non-Goals

**Goals:**
- Đơn POS đi qua đúng `ICheckoutService`/`ICouponService`/`OrderService`/`IOrderStockService` như đơn online, không có đường tính tiền thứ hai.
- Máy POS không giữ bí mật nào cho phép vào trang quản trị: cookie admin không ra khỏi BackOfficeWeb, và host POS chỉ có các endpoint bán hàng.
- Ứng dụng desktop dùng lại cách làm của BackOfficeWeb (React 19, shadcn `base-nova`, TanStack Query, i18n khoá tiếng Việt), chỉ dùng Rust cho phần cứng và hệ điều hành.

**Non-Goals:**
- Không làm runtime chung cho BackOfficeWeb và POS (monorepo, package UI dùng chung). Mỗi app tự cài shadcn từ registry.
- Không có service chạy nền trong host POS. `RunsBackgroundJobs` vẫn chỉ bật ở BackOfficeApi.
- Không đồng bộ ngược từ máy lên server ngoài các lệnh API.

## Decisions

### 1. Bố cục module và host

```
src/Core/Modules/VibeCommerce.Module.Pos                (Core: entity, service bán hàng / ca / VietQR)
src/BackOffice/Modules/VibeCommerce.Module.Pos.BackOffice      (IPosRegisterAdminService, IPosShiftAdminService, cài đặt)
src/BackOfficeApi/Modules/VibeCommerce.Module.Pos.BackOfficeApi (api/pos-registers, api/pos-shifts, api/pos/settings)
src/FrontStorePosApi/VibeCommerce.FrontStorePosApi             (host mới, https://localhost:7400, prod 127.0.0.1:5400)
src/FrontStorePosApi/Modules/VibeCommerce.Module.Core.FrontStorePosApi  (PosApiControllerBase, auth thiết bị + thu ngân)
src/FrontStorePosApi/Modules/VibeCommerce.Module.Pos.FrontStorePosApi   (catalog, customers, sales, shifts, receipts)
src/FrontStorePos                                          (ứng dụng Tauri 2 + React, không phải project .NET)
```

- **Kind mới `FrontStorePosApi`.** Theo luật mặc định, nó chỉ được nạp bởi host cùng kind. Host POS **không** nạp module FrontStore: đó là logic của người mua, có tạo khách vãng lai, giỏ hàng và cổng thanh toán online.
- **Logic bán hàng ở core `Module.Pos`.** Logic này cần entity riêng và cần gọi Orders, Checkouts, Inventory, Pricing, mà chỉ module core mới được khai báo entity. Controller POS chỉ mỏng như BackOfficeApi: không repository, không DbContext.
- **Đã cân nhắc** thêm kind `FrontStorePos` (lớp logic riêng như FrontStore). Bỏ vì chỉ một host dùng. Khi có app POS thứ hai (mobile) thì tách sau.
- `ModuleKind.CanBeLoadedBy` không cần nhánh mới. `AccountTypes`:
  - `AcceptedBy(FrontStorePosApi) = [Staff]`;
  - `DefaultFor(FrontStorePosApi) = Staff`.
- **ArchitectureTests** thêm luật cho kind mới, giống FrontStoreApi:
  - không entity hay `ICustomModelBuilder`;
  - chỉ `ControllerBase`, không repository hay DbContext trong controller;
  - không tham chiếu module BackOffice, BackOfficeApi, FrontStore, FrontStoreWeb hay FrontStoreApi;
  - `modules.json` của host liệt kê đủ module core định hình DB.

### 2. Xác thực hai lớp: thiết bị + thu ngân

- **Thiết bị.**
  - `PosDevice` lưu `RegisterId`, `Name`, `SecretHash` (SHA-256 của 32 byte ngẫu nhiên), `PairedOn`, `LastSeenOn`, `RevokedOn`.
  - Mã ghép `PosPairingCode` lưu: mã 8 ký tự không có ký tự dễ nhầm, băm SHA-256, `ExpiresOn` +10 phút, `UsedOn`, một mã còn hiệu lực cho mỗi máy.
  - Ghép thành công trả `deviceId` và `secret` đúng một lần. Ứng dụng lưu chúng vào keychain/Credential Manager/Secret Service qua crate `keyring`.
  - Mỗi request mang header `X-Pos-Device: {deviceId}.{secret}`. `PosDeviceMiddleware` (Core.FrontStorePosApi) chạy trước authentication:
    - tra thiết bị theo khoá chính, so băm bằng `CryptographicOperations.FixedTimeEquals`;
    - kiểm thiết bị chưa bị thu hồi và máy còn dùng;
    - đặt `IPosContext` (thiết bị, máy, kho) cho request;
    - cập nhật `LastSeenOn` tối đa mỗi phút một lần.
  - **Không cache trạng thái thu hồi**: thu hồi thực hiện ở host back office, mỗi request chỉ tốn một lần tra theo khoá chính, và spec yêu cầu chặn ngay ở request kế tiếp.
  - Chỉ `POST pos/v1/devices/pair` và `GET pos/v1/health` không cần thiết bị.
- **Thu ngân.**
  - Identity bearer scheme của chính host này: access 15 phút, refresh 12 giờ.
  - `POST pos/v1/auth/login { email, password }` → `{ requiresTwoFactor }` hoặc token. Bước 2FA là `POST auth/login-2fa { code, useRecoveryCode }`, theo mẫu của `AccountApiController`. Ngoài ra có `auth/refresh` và `auth/logout`.
  - Token mang claim `vibe:pos-device`. Middleware từ chối token dùng ở thiết bị khác thiết bị đã đăng nhập, để token bị lộ không dùng được ở máy khác.
  - Refresh kiểm lại: security stamp (đường `ValidateSecurityStampAsync` sẵn có), tài khoản còn hoạt động, còn quyền `pos.sell`.
  - Khoá tài khoản (lockout) và rate limit `PosRateLimits.Auth` (10/phút theo IP) và `PosRateLimits.Pair` (5/phút theo IP).
- **Đã cân nhắc** chỉ dùng token thu ngân, không có khoá thiết bị. Bỏ: mật khẩu nhân viên lộ thì bán được từ bất cứ đâu, và không gắn được đơn với một máy đáng tin.
- **Đã cân nhắc** chỉ dùng khoá thiết bị, thu ngân chọn tên. Bỏ: không biết ai thu tiền, không có 2FA.
- **Quyền.**
  - Chuyển phần **đọc** quyền (`IPermissionService` đọc role claims + cache `vibe:role-permissions` + xoá khi có thông báo `permissions`) từ Core.BackOffice xuống `Module.Core`.
  - `PermissionPolicyProvider`/`PermissionHandler` chuyển cùng vào `Module.Core` (`Security/PermissionService.cs`, đăng ký bằng `services.AddVibePermissions()` ở phần core của từng host nhân viên), để hai host dùng cùng `[RequirePermission]`. `RequireStaff()` chuyển vào `Infrastructure/Security/StaffAuthorization`.
  - Phần sửa quyền, cấp vai trò và chống leo quyền ở lại Core.BackOffice.
  - Fallback policy của host POS: đã đăng nhập + claim `vibe:account = staff` + `pos.sell`.
  - Các quyền POS được khai báo bởi `PosPermissionProvider` trong `Module.Pos` (core), để ma trận vai trò của back office và host POS thấy cùng một bộ.

### 3. Entity của `Module.Pos`

| Entity | Trường chính | Ghi chú |
|---|---|---|
| `PosRegister` | `Name`, `Code` (unique, so không phân biệt hoa thường), `WarehouseId`, `IsActive` | kho phải đang hoạt động và không thuộc người bán |
| `PosDevice`, `PosPairingCode` | xem mục 2 | |
| `PosShift` | `RegisterId`, `CashierId`, `OpenedOn`, `OpeningCash`, `ClosedOn`, `ClosedById`, `CountedCash`, `ExpectedCash`, `Difference`, `CloseNote`, `Status` | unique index có lọc: một ca `Open` cho mỗi máy |
| `PosCashMovement` | `ShiftId`, `Type` (PayIn/PayOut/DrawerOpen), `Amount`, `Reason`, `UserId`, `CreatedOn` | chỉ thêm, không sửa hay xoá; DrawerOpen có số tiền 0 |
| `PosSale` | `OrderId` (unique), `RegisterId`, `ShiftId`, `DeviceId`, `CashierId`, `ClientSaleId` (Guid), `RequestHash`, `Tendered`, `Change`, `PrintCount` | unique (`RegisterId`, `ClientSaleId`) |

- `Order` chỉ thêm hai cột chung, có ích ngoài POS:
  - `SalesChannel` (Online = 1, Pos = 2; mặc định Online; migration điền 1);
  - `StockWarehouseId` (kho chỉ định để giữ và xuất hàng; null = theo ưu tiên như hiện tại).
- Các trường chỉ riêng POS nằm ở `PosSale`, để `Order` gọn.
- **Đã cân nhắc** gắn `PosRegisterId`/`PosShiftId` thẳng vào `Order`. Bỏ: Orders (core) sẽ phải biết về POS, mà POS đã phụ thuộc Orders.

### 4. Luồng bán: một service, một transaction

`IPosSaleService` (`Module.Pos`) có các lệnh:
- `Quote(lines, customerId, coupon)`: chỉ tính, không ghi gì. Tạo checkout tạm và tính bằng đúng `ICheckoutService` như `Sell` trong một transaction (`IPosStore`) rồi rollback và xoá change tracker, nên tổng của bản tính luôn khớp đơn. Dòng không còn bán được trả `sellable = false`, dòng thiếu hàng trả `short = true`; cả hai làm `canPay = false`.
- `Sell(clientSaleId, lines, customerId, coupon, payment)`.
- `ConfirmTransfer(orderId, reference)`.
- `CancelTransfer(orderId)`.
- `Receipt(orderId, reprint)`.

```
Sell ----> kiểm ca mở của thu ngân, giỏ hợp lệ, PosSale(RegisterId, ClientSaleId)?
   |         đã có, cùng RequestHash   --> trả lại đơn cũ (idempotent)
   |         đã có, khác RequestHash   --> 409 pos-sale-id-conflict
   v
 [BEGIN TRANSACTION]
   Checkout (customer, items, coupon; giao tại quầy, địa chỉ = địa chỉ kho)
   OrderService.CreateOrder(..., OrderCreateOptions {
       SalesChannel = Pos, StockWarehouseId = kho của máy,
       AttachAffiliate = false, InStoreShipping = true })
        --> OrderCreated --> OrderStockHandler.Reserve (chỉ kho chỉ định; thiếu --> lỗi, rollback)
   PosSale(...)
   cash:   Payment(PosCash, tổng đơn, Succeeded); Order --> Complete
             --> OrderChanged --> backflush từ phần đang giữ (Sale) + điểm thưởng
   vietqr: Order ở PendingPayment, giữ hàng; trả payload VietQR
 [COMMIT] --> dữ liệu hoá đơn
```

- **Transaction bao ngoài.** `OrderService.CreateOrder` hiện tự `BeginTransaction()`. Đổi thành "chỉ mở khi chưa có transaction" (`Database.CurrentTransaction == null`), để `PosSaleService` bọc cả lệnh bán (checkout, đơn, giữ hàng, thanh toán, chuyển trạng thái, `PosSale`) trong một transaction và một execution strategy. Đường online giữ nguyên hành vi.
- **`OrderCreateOptions`** là tham số tuỳ chọn mới của overload có địa chỉ:
  - `InStoreShipping`: bỏ qua `ValidateShippingMethod`, ghi `ShippingMethod = "InStore"`, phí 0.
  - `AttachAffiliate = false`: không gọi `AffiliateForOrder`.
  - Kiểm tồn đầu hàm bỏ qua khi có `StockWarehouseId`, vì `Reserve` tại kho đó mới là phép kiểm đúng.
  - Admin hiện nhãn "Tại quầy" cho `InStore`.
- **`OrderStockService.Reserve`.** Khi `Order.StockWarehouseId` có giá trị thì chỉ xét kho đó, cả dòng thường lẫn thành phần combo. Thiếu hàng thì trả lỗi "There are only {n} items available…" như cũ. POS ánh xạ lỗi này sang 422 `pos-out-of-stock` kèm `productId` và `available`.
- **Idempotency.** `RequestHash` = SHA-256 của các dòng đã sắp xếp + khách + mã giảm giá + phương thức. Unique index (`RegisterId`, `ClientSaleId`) chặn tranh chấp khi hai request trùng đến cùng lúc: bên thua bắt lỗi unique rồi đọc lại đơn.
- **Thuế.**
  - Checkout POS lấy địa chỉ kho làm địa chỉ giao để `ITaxService` tính theo nơi bán.
  - `OrderAddress` cho giao và thanh toán được chép từ địa chỉ kho, kèm tên và điện thoại khách khi có.
  - Cách làm theo `AdminCheckoutService.UpdateTaxAndShippingPrices`; phần dùng chung được tách thành hàm của `ICheckoutService` nếu cần.
- **Lệnh bán khi chạy (bổ sung lúc làm).**
  - `POST pos/v1/sales` nhận `clientSaleId`, các dòng, khách, mã giảm giá và `payment { method: "cash" | "vietqr", tendered }`. Trả 201 khi tạo đơn mới, 200 kèm `replayed = true` khi máy gửi lại đúng lệnh cũ, 409 `pos-sale-id-conflict` khi dùng lại mã cho giỏ khác.
  - Trước khi mở transaction: kiểm ca mở của thu ngân, giỏ, mã lệnh đã có chưa, dòng không còn bán được (`pos-product-not-sellable`), tồn ở kho của máy (`pos-out-of-stock` kèm `shortages`: `productId`, `name`, `quantity`, `available`).
  - Trong transaction, `pg_advisory_xact_lock(registerId, hash(clientSaleId))` xếp hàng các bản sao cùng lệnh; bên đến sau thấy đơn đã có và trả lại đơn đó. Unique index vẫn là chốt cuối: lỗi unique thì đọc lại đơn.
  - Tiền khách đưa thiếu so với tổng (`pos-cash-insufficient`) bị từ chối trước khi tạo đơn. Mã giảm giá không dùng được lúc bán: `pos-coupon-invalid`. `RequestHash` không gồm tiền khách đưa.
  - `OrderCreateOptions.DeferAfterCreated`: POS tự phát `AfterOrderCreated` (email xác nhận) sau khi commit, để đơn bị rollback không gửi email.
  - `OrderCreatedClearCartHandler` bỏ qua đơn POS: bán tại quầy không xoá giỏ online của khách.
- **Chuyển khoản khi chạy (bổ sung lúc làm).** `GET pos/v1/sales/payment-methods` trả `cash`, thêm `vietqr` (ngân hàng, số và tên tài khoản) khi đã cài tài khoản. Lệnh bán VietQR trả `vietQr { payload, bankBin, bankName, accountNumber, accountName, amount, content }`; gửi lại lệnh đó trả lại cùng mã. `confirm-transfer` và `cancel-transfer` cần ca mở của thu ngân, chỉ nhận đơn của chính máy (đơn máy khác 404 `pos-order-not-found`). Xác nhận lần hai hoặc huỷ lần hai trả 200 với `replayed = true`. Huỷ đơn tiền mặt hoặc đơn đã nhận tiền: `pos-order-already-paid`; xác nhận đơn tiền mặt hoặc đơn đã huỷ: `pos-order-not-pending-transfer`.
- **Hoá đơn khi chạy (bổ sung lúc làm).** `IPosReceiptService.Print` (`GET pos/v1/sales/{orderId}/receipt?reprint=`): khối cửa hàng là kho của máy (tên, địa chỉ, điện thoại), trên đó là `ReceiptHeader`; dòng in giá trước giảm × số lượng, giảm giá của dòng riêng; giờ theo `ToStoreTime`. Mỗi lần gọi tăng `PrintCount` bằng UPDATE trong DB; `isReprint` = có `reprint=true` hoặc đã in trước đó. Máy chủ không biết giấy có ra hay không, nên lần in hỏng (máy in tắt) vẫn được đếm: tờ đầu tiên in được sau đó ghi "Bản in lại (lần n)". Lỗi máy in hiện bằng tiếng Việt theo `kind` của plugin (`unreachable` / `invalid` / `unsupported` / `failed`), chi tiết gốc ghi ra console. Đơn chưa thanh toán (chờ chuyển khoản, đã huỷ): 422 `pos-order-not-paid`. Lệnh bán không kèm hoá đơn: app gọi `receipt` ngay sau khi bán xong.
- **Huỷ chuyển khoản.** `CancelTransfer` đưa đơn sang Canceled qua đường đổi trạng thái sẵn có, nên `OrderStockHandler` trả hàng giữ và điểm thưởng/hoa hồng không phát sinh.
- **Xác nhận chuyển khoản.** `ConfirmTransfer` claim đơn bằng UPDATE có điều kiện trên `OrderStatus = PendingPayment`, giống `RecordPayment`, nên bấm hai lần chỉ ghi một khoản.

### 5. Khách lẻ và khách tạo nhanh

- **"Khách lẻ".**
  - Migrator seed một tài khoản Customer, vai trò `guest`, `IsActive = false` (không đăng nhập được), `Email = null`, `UserName = walk-in@pos.invalid`.
  - Id của nó lưu trong setting `Pos.WalkInCustomerId`.
  - Vai trò `guest` sẵn có đã làm handler điểm thưởng bỏ qua.
- **Email.** `IOrderEmailService.SendEmailToUser` (và email trả hàng, thẻ quà tặng) bỏ qua tài khoản không có `Email`. Đây là luật chung, không chỉ cho POS.
- **Khách tạo nhanh** (`ICustomerAccountService` không nạp được vì thuộc FrontStore):
  - `IPosCustomerService` trong `Module.Pos` tạo Customer, vai trò `customer`.
  - Email tuỳ chọn: thiếu thì `UserName = pos-{guid}@pos.invalid`, `Email = null`. Tài khoản này đăng nhập storefront được sau khi khách tự thêm email; việc đó ngoài phạm vi v1.
  - Có email thì kiểm trùng như mọi tài khoản.
  - Tạo không mật khẩu; số điện thoại bắt buộc (≥ 6 chữ số). Phát `CustomerRegistered` như đăng ký trên web, nên khách nhận điểm đăng ký khi chương trình điểm thưởng bật.
  - Tìm khách: số điện thoại (`PhoneNumber` và điện thoại trong sổ địa chỉ; bỏ khoảng trắng, dấu chấm, gạch ngang, `+84` coi như `0`), email (chuỗi có `@`), tên qua `WhereContainsText`; chỉ `AccountType == Customer`, không gồm vai trò `guest`. Tối đa 20 kết quả.
- **Đã cân nhắc** để `Order.CustomerId` nullable cho khách lẻ. Bỏ: rất nhiều chỗ (checkout, email, báo cáo, điểm thưởng) giả định đơn có khách.

### 6. Thanh toán và VietQR

- `Payment.PaymentMethod` dùng `"PosCash"` và `"PosVietQr"`. Không thêm dòng `PaymentProvider`, nên chúng không hiện ở `payment-methods` của storefront. Admin có nhãn riêng cho hai giá trị này.
- `Order.PaymentMethod` lấy cùng giá trị. Tiền mặt dự kiến của ca = đầu ca + Σ thanh toán `PosCash` thành công của các đơn trong ca + PayIn − PayOut. Tính từ dữ liệu khi đóng ca, không cộng dồn trong lúc bán.
- Ca (`IPosShiftService`): thu ngân mở lại khi ca của chính mình đang mở thì nhận lại ca đó (app gửi lại sau rớt mạng), ca của người khác thì 422 `pos-shift-open-by-other`. Các mã khác: `pos-shift-not-open`, `pos-shift-closed`, `pos-shift-has-pending-payments` (POS API kèm `orderIds`, admin ghi số đơn trong thông báo), `pos-shift-note-required`, `pos-amount-invalid`, `pos-reason-required`. Báo cáo ca chỉ đếm đơn đã thành giao dịch bán (không tính `PendingPayment`, `PaymentFailed`, `Canceled`, `Refunded`). Bộ lọc chênh lệch của admin nhận `yes`, `short` (thiếu) và `over` (thừa).
- **`VietQrPayload.Build(bin, account, amount, content)`** (C#, `Module.Pos`), theo chuẩn EMVCo MPM của NAPAS:
  - `00` = `01`;
  - `01` = `12` (QR động có số tiền);
  - `38` = GUID `A000000727` + (BIN, số tài khoản) + dịch vụ `QRIBFTTA`;
  - `53` = `704`;
  - `54` = số tiền nguyên;
  - `58` = `VN`;
  - `62.08` = nội dung;
  - `63` = CRC16-CCITT (0x1021, khởi tạo 0xFFFF).
  - Nội dung: tiền tố + số đơn, bỏ dấu, chỉ `[A-Z0-9 ]`, cắt 25 ký tự.
  - Không truyền số tiền thì ra QR tĩnh (`01` = `11`, không có `54`), để unit test đối chiếu từng ký tự với chuỗi VietQR tĩnh đã công bố (Techcombank, CRC `34A0`), cùng giá trị kiểm chuẩn CRC `123456789` → `29B1`.
  - Unit test trong `test/VibeCommerce.Module.Pos.Tests`.
  - App vẽ QR từ chuỗi bằng npm `qrcode`.
- **Đã cân nhắc** gọi API ảnh `img.vietqr.io`. Bỏ: phụ thuộc dịch vụ ngoài, lộ số tiền và nội dung ra ngoài, và không chạy khi mạng chậm.
- **Danh sách ngân hàng** (BIN + tên viết tắt) là JSON nhúng trong `Module.Pos`, dùng cho ô chọn ở admin.
- **Cài đặt** `Pos.*` (`PosSettings.Read`, seed ẩn): `VietQrBankBin`, `VietQrAccountNumber`, `VietQrAccountName`, `VietQrContentPrefix`, `ReceiptHeader`, `ReceiptFooter`, `ReceiptTaxCode`, `WalkInCustomerId`. Đổi cài đặt đi qua `AppSetting` + `pg_notify settings`, nên host POS đọc giá trị mới mà không cần khởi động lại.

### 7. Danh mục cho máy và khi mất mạng

- **API.**
  - `GET pos/v1/catalog?since=` trả `{ serverTime, products[], removedIds[] }`. Phân trang theo id (`afterId`, 500 dòng mỗi trang).
  - `since` so với `Product.LatestUpdatedOn`. Tồn kho đổi không làm đổi `LatestUpdatedOn`, nên `since` còn lấy thêm các sản phẩm có `StockMovement` tại kho của máy sau mốc đó.
  - `removedIds` gồm các sản phẩm đã sửa sau mốc mà không còn bán được. Sản phẩm bị xoá cứng thì không có trong đó; app tải lại toàn bộ mỗi lần mở ca để dọn.
- **Ở máy.**
  - Danh mục nằm trong IndexedDB (Dexie, index `gtin`, `skuLower`) trong webview của Tauri. Không cần Rust cho phần này.
  - Giỏ đang lập và lệnh bán đang chờ trả lời nằm trong IndexedDB, nên giữ được qua lần khởi động lại.
- **Mạng.**
  - TanStack Query `onlineManager` lấy tín hiệu từ một ping `GET pos/v1/health` mỗi 10 giây cộng với lỗi mạng của các request khác.
  - Mất mạng: banner, khoá nút thanh toán, `Quote` không chạy.
  - Có mạng lại: `Quote` chạy lại, rồi gửi lại các lệnh bán còn chờ theo `clientSaleId`.
  - Timeout của lệnh bán là 20 giây, rồi chuyển sang trạng thái "Đang xác nhận" chứ không coi là thất bại.
- **Gọi HTTP (đổi lúc làm).** Webview gọi API bằng lệnh Rust `pos_request { method, path, headers, body, timeoutMs }` (reqwest, rustls + bộ kiểm chứng chỉ của hệ điều hành, nên chứng chỉ dev ASP.NET đã tin trên máy cũng dùng được).
  - `path` phải bắt đầu bằng `/pos/v1/`; Rust ghép với địa chỉ máy chủ lưu lúc ghép và kiểm lại sau khi chuẩn hoá (không thoát ra host hay prefix khác). Header JS được gửi chỉ gồm `authorization`, `content-type`, `accept`, `accept-language`, `x-request-id`; không theo redirect.
  - Rust gắn `X-Pos-Device` từ keyring, nên JavaScript không đọc được khoá.
  - CSP của app là `connect-src ipc: http://ipc.localhost`, nên `fetch` từ webview tới bất kỳ host nào (kể cả máy chủ đã ghép) đều bị chặn; chỉ còn đường IPC. Trên desktop, `tauri dev` nạp thẳng trang từ Vite nên không có CSP; bản build có CSP.
  - Lệnh `pos_request`, `pos_pair`, `pos_unpair`, `pos_device` khai báo trong app manifest (`build.rs`), chỉ capability của cửa sổ `main` được gọi (cửa sổ khách thì không).
  - **Đã cân nhắc** `@tauri-apps/plugin-http` như bản thiết kế đầu. Bỏ: plugin không cho Rust gắn header, nên JS phải cầm khoá thiết bị; scope của nó cũng chỉ là danh sách URL cố định lúc build.

### 8. Ứng dụng desktop

- **Nền tảng.**
  - Tauri 2, React 19 + Vite, TypeScript, Tailwind 4, shadcn/ui `base-nova` cài bằng CLI, Inter, i18n `t()` + `src/locales/en.json` như BackOfficeWeb.
  - Trạng thái: TanStack Query cho dữ liệu server, zustand cho giỏ và cài đặt máy.
- **Cửa sổ.**
  - `main` là màn hình bán hàng.
  - `customer` là `WebviewWindow` toàn màn hình, không viền, đặt trên màn hình chọn trong cài đặt (`availableMonitors`), được nhớ vị trí bằng `plugin-window-state`.
  - Trạng thái màn hình khách (`idle | cart | qr | thanks`) được gửi bằng `emitTo('customer', …)`. Cửa sổ khách không gọi API.
  - **Bổ sung lúc làm.** Cả hai cửa sổ tắt `backgroundThrottling` (macOS 14+), và bản macOS có `Info.plist` với `NSAppSleepDisabled`. Lý do: khi app nằm sau cửa sổ khác, WebKit và App Nap hãm timer, làm ping mạng, đồng bộ danh mục, gửi lại lệnh chờ và cả lần đăng nhập trễ hàng chục giây; còn cửa sổ khách thì không bao giờ được focus.
  - **Đổi lúc làm.** Cửa sổ khách không nhớ vị trí: mỗi lần mở, app đặt nó theo toạ độ logic của màn hình đã chọn rồi bật toàn màn hình, nên `plugin-window-state` bỏ qua nhãn `customer` (`with_denylist`). Cửa sổ chỉ mở khi máy có hơn một màn hình và màn hình chọn không phải màn hình chính. Nó nạp `index.html?view=customer`, báo `customer-ready` cho `main` để nhận lại trạng thái hiện tại; capability `customer` chỉ có quyền sự kiện. Đóng cửa sổ `main` thì thoát cả app.
- **Máy quét.**
  - Bắt `keydown` ở `window`. Một chuỗi ≥ 6 ký tự, mỗi phím cách nhau < 35 ms, kết thúc bằng Enter, được coi là một lần quét. Bỏ qua khi tiêu điểm ở `input`/`textarea` khác ô quét.
  - Tra mã: IndexedDB trước, rồi `GET pos/v1/products/lookup?code=`.
  - Âm báo bằng WebAudio.
- **In** (plugin Rust riêng `tauri-plugin-vibe-printer` trong `src-tauri/plugins/printer`):
  - Hoá đơn dựng thành HTML/canvas trong webview, rộng 384 điểm (58 mm) hoặc 576 điểm (80 mm). Lấy ảnh 1-bit (ngưỡng/dither), rồi gửi sang Rust.
  - Rust ghép lệnh ESC/POS `GS v 0` (raster), `GS V` (cắt giấy) và `ESC p 0 25 250` (mở két).
  - Có hai đường truyền:
    - `tcp://ip:9100`;
    - hàng in hệ điều hành ở chế độ RAW: Windows `OpenPrinter`/`WritePrinter` với kiểu `RAW` (crate `windows`), macOS/Linux `lp -d <queue> -o raw`.
  - Lệnh `list_printers`, `print_raster`, `open_drawer`, `test_print`.
  - **Đã cân nhắc** in chữ theo code page của máy in. Bỏ: phần lớn máy in nhiệt bán ở Việt Nam không có code page tiếng Việt đầy đủ (TCVN3/Windows-1258 không đồng nhất). In ảnh chậm hơn một chút nhưng luôn đúng dấu và in được logo, QR.
  - **Bổ sung lúc làm.**
    - Hoá đơn luôn in tiếng Việt, kể cả khi giao diện thu ngân là tiếng Anh: hoá đơn là chứng từ đưa khách.
    - Setting `Pos.ReceiptLogo` (tên tệp trong thư viện ảnh, chọn ở trang cài đặt POS) và `Pos.ReceiptQrUrl` (đường dẫn http(s) đầy đủ, có thể chứa `{orderId}`). `GET sales/{orderId}/receipt` trả `logoUrl` (`/user-content/…`) và `qrUrl` đã thay số đơn. App tải logo qua lệnh Rust `pos_image` (chỉ đường dẫn `/user-content/`, chỉ PNG/JPEG/GIF/WebP ≤ 2 MB, trả base64), vì CSP chặn mọi `fetch`; logo được dither Floyd–Steinberg, chữ dùng ngưỡng 150.
    - Cài đặt máy có "Chân mở két" (chân 2 = `ESC p 0`, chân 5 = `ESC p 1`), vì két các hãng nối khác nhau.
    - Báo cáo ca in được (`GET shifts/{id}/report`) và có trang in thử (dấu tiếng Việt + QR).
  - **Đã cân nhắc** in qua hộp thoại in của webview. Bỏ: không mở két được, không cắt giấy được, và hiện hộp thoại.
- **Lưu trữ.**
  - Cài đặt của máy (máy in, khổ giấy, màn hình khách) qua `plugin-store`; ngôn ngữ giao diện ở `localStorage` như BackOfficeWeb.
  - Khoá thiết bị qua crate `keyring` (service `vn.vibecommerce.pos`), bằng các hàm Rust `device_secret_get/set/clear`. Đây không phải lệnh cho webview: webview chỉ có `pos_pair` (ghép, lưu khoá), `pos_unpair` (quên khoá) và `pos_device` (máy chủ, `deviceId`, quầy). Phần không bí mật nằm ở `pairing.json` trong thư mục cấu hình của app, cũng chỉ Rust ghi.
  - Địa chỉ máy chủ: chỉ `https`, trừ `http` tới `localhost`/`127.0.0.1`/`::1`; không kèm đường dẫn, query hay tài khoản (`server::normalize_server_url`, có test Rust).
  - Token thu ngân giữ trong `sessionStorage`: còn khi tải lại cửa sổ, mất khi tắt app. **Bổ sung lúc làm:** thông tin thu ngân (`auth/me`) cũng được giữ trong `sessionStorage`, gắn với `deviceId`; tải lại cửa sổ lúc mất mạng hoặc server lỗi 5xx thì vẫn vào màn hình bán (ở trạng thái mất mạng) thay vì bị đăng xuất. Làm mới 1 phút trước khi hết hạn (hẹn giờ + khi gọi), một lần làm mới dùng chung cho các request đồng thời; 401 thì làm mới rồi gửi lại một lần; `device-not-paired` thì quên khoá và về màn hình ghép kèm thông báo.
  - `GET pos/v1/auth/me` có thêm `store { currencyCulture, currencyDecimalPlace }` để app định dạng tiền như trang quản trị.
- **Bổ sung lúc làm.** `GET pos/v1/shifts/current/sales` liệt kê đơn trong ca đang mở của máy (nút "Đơn trong ca": xem, in lại, xác nhận hoặc huỷ chuyển khoản còn chờ).
- **Tài liệu API (bổ sung lúc làm).** `/docs` (Scalar) và `/openapi/v1.json` của host POS chỉ mở (`AllowAnonymous`) khi chạy Development; ở môi trường khác chính sách mặc định `pos.sell` khoá chúng như mọi endpoint không khai báo gì, giống `/openapi` của back office.
- **Phím tắt:** F2 tìm, F4 khách, F8 tiền mặt, F9 chuyển khoản, F10 in lại, Esc đóng hộp thoại, Ctrl+Delete huỷ giỏ.
- **Phát hành.**
  - GitHub Actions matrix (windows-latest, macos-latest arm64 + x64, ubuntu-22.04) chạy `tauri-action`.
  - Bản Windows ký Authenticode; bản macOS ký Developer ID + notarize.
  - `plugin-updater` có khoá công khai nhúng trong app; manifest `latest.json` phục vụ tĩnh qua Caddy tại `https://pos.example.vn/releases/`.
  - Updater không chạy khi giỏ có hàng hoặc còn lệnh chờ.
  - **Đổi lúc làm.**
    - App kiểm cập nhật lúc khởi động và sau khi đóng ca, không bao giờ trong lúc bán (giỏ, lệnh chờ hoặc chuyển khoản đang chờ, trong bộ nhớ hay IndexedDB). Hộp thoại "Có phiên bản mới": "Để sau" hoặc "Cập nhật và khởi động lại" (`downloadAndInstall` rồi `relaunch()` của `plugin-process`).
    - `tauri.conf.json` để `createUpdaterArtifacts = false`, để bản build ở máy dev không cần khoá ký. Workflow `pos-release.yml` (tag `pos-v*`) sinh `tauri.release.conf.json` (phiên bản lấy từ tag; updater chỉ bật khi repo có secret khoá ký) và truyền bằng `--config`. Release GitHub ở dạng nháp; job `feed` gom `latest.json` và các gói thành artifact `releases/` (URL đã đổi sang `https://pos.example.vn/releases/`) để chép lên `/opt/vibecommerce/releases` của VPS.

### 9. Trang quản trị

- **Nav.** Thư mục "Bán hàng > Bán tại quầy":
  - Máy bán hàng (`/pos-registers`): bảng + dialog `:id` với kho, thiết bị (ghép/thu hồi) và mã ghép hiện kèm địa chỉ máy chủ (`PosApi:PublicUrl`, cấu hình ở BackOfficeApi).
  - Ca bán hàng (`/pos-shifts`): lưới có bộ lọc máy, thu ngân, ngày, `?difference=yes`; dialog `:id` là báo cáo ca và nút đóng hộ.
  - Cài đặt POS (`/pos-settings`).
- **Đơn hàng.** `api/orders/grid` thêm bộ lọc `?channel=pos|online`. Chi tiết đơn có mục "Bán tại quầy" (máy, ca, thu ngân, tiền khách đưa, tiền thối).
- **Quyền.**
  - Lớp controller: `pos.view`; các lệnh ghi: `pos.manage`.
  - Đóng hộ ca: `pos.manage`.

### 10. Triển khai

- `deploy/publish.sh` thêm `src/FrontStorePosApi/VibeCommerce.FrontStorePosApi:posapi`.
- `deploy/systemd/vibecommerce-posapi.service` dùng port 5400.
- Caddy thêm site `pos.example.vn` gồm reverse proxy `/pos/v1/*` và file tĩnh `/releases/*`.
- `vibecommerce.env.example` thêm `PosApi__*`.
- **Bổ sung lúc làm.** Site Caddy của POS còn chuyển `/user-content/*` tới host POS (logo hoá đơn); mọi đường dẫn khác trả 404.
- Host POS dùng chung data-protection keys (`DataProtection:KeysPath`), vì token bearer được bảo vệ bằng các khoá đó.

### 11. Kiểu bán hàng theo quầy: bán lẻ và nhà hàng (bổ sung sau v1)

Người dùng yêu cầu thêm "template bán nhà hàng" và chốt: kiểu bán chọn theo quầy; bếp nhận phiếu in ESC/POS; v1 gồm tại chỗ / mang đi / giao, ghi chú và tuỳ chọn món, chuyển / gộp bàn, tách hoá đơn, phí phục vụ (sơ đồ bàn và đơn đang mở luôn có). Làm thẳng, không mở change mới.

- **Kiểu bán.** `PosRegister.Template`: Retail 1 (mặc định, mọi quầy cũ) / Restaurant 2. Chỉ đổi được khi quầy không có ca mở và không có đơn bàn đang mở. `auth/me` trả `register.template` = `"retail"` | `"restaurant"`; app chọn màn hình theo đó.
- **Dữ liệu (Module.Pos).**
  - `PosTableArea`, `PosTable` theo quầy (tên duy nhất trong các bàn đang dùng; bàn từng có đơn thì ẩn chứ không xoá).
  - `PosTab` (đơn bàn): loại DineIn 1 / Takeaway 2 / Delivery 3, trạng thái Open 1 / Closed 2 / Canceled 3 / Merged 4, số khách, liên hệ, địa chỉ giao, khách hàng. Giao hàng bắt buộc tên, điện thoại, địa chỉ.
  - `PosTabLine`: sản phẩm, số lượng, `VoidedQuantity` + lý do, `PaidQuantity`, `UnitPrice` (giá lúc gửi bếp, gồm giá món thêm), ghi chú, tuỳ chọn (JSON), bếp, `BatchId`.
  - `PosKitchenStation` (+ danh mục), `PosKitchenTicket` (Order 1 / Void 2 / Move 3, `PrintCount`).
  - `PosModifierGroup` (+ lựa chọn, danh mục, sản phẩm): min/max chọn; lựa chọn có sản phẩm = món thêm, bán thành dòng đơn riêng với số lượng bằng món chính.
  - `Order.ServiceChargeAmount`; settings `Pos.ServiceChargePercent` (0–50) và `Pos.ServiceChargeDineInOnly`.
- **Quy tắc.**
  - Món chỉ vào đơn bàn khi "Gửi bếp" (một lượt = một `BatchId`, gửi lại cùng id không thêm lần hai). Món chưa gửi là nháp trên máy (IndexedDB `drafts`, theo đơn).
  - Món đã gửi không sửa: huỷ có lý do (phiếu "HUỶ MÓN" cho bếp). Đơn hết món còn phải trả thì tự đóng.
  - Bếp của món: danh mục của món (gồm danh mục con), không khớp thì bếp đầu tiên.
  - Nhóm tuỳ chọn áp theo danh mục (gồm danh mục con) hoặc theo sản phẩm (hoặc sản phẩm cha).
  - Chuyển bàn: chỉ đơn tại chỗ, sang bàn trống; mỗi bếp có món nhận phiếu "CHUYỂN BÀN". Gộp: khoá đơn id nhỏ trước, từ chối khi đơn nguồn có hoá đơn chờ chuyển khoản.
  - Huỷ đơn: chỉ khi không còn món phải trả và chưa trả hoá đơn nào; có món thì cần lý do.
  - Mỗi thay đổi đơn khoá đơn bằng advisory lock (`IPosStore.LockTab`, không gian khoá -7001).
- **Thanh toán.** Mỗi hoá đơn là một lần bán POS bình thường (`PosSale.TabId`, phân bổ dòng `TabAllocations`): chọn số lượng từng món (tách hoá đơn), khách và mã giảm giá; báo giá như bán lẻ cộng phí phục vụ = % × (tạm tính − giảm giá), làm tròn theo `Global.CurrencyDecimalPlace`. VietQR giữ `PaidQuantity` cho tới khi xác nhận; huỷ chuyển khoản trả số lượng về đơn. `clientSaleId` cũ gửi lại trả về hoá đơn đã tạo.
- **API (`pos/v1`, 422 `pos-not-restaurant` với quầy bán lẻ).** `menu`, `floor`, `tabs` (POST), `tabs/{id}` (GET/PUT), `tabs/{id}/send|move|merge|cancel|quote|pre-bill|pay|tickets`, `tabs/{id}/lines/{lineId}/void`, `tickets/{id}/print`.
- **Trang quản trị.** Cột và trường "Kiểu bán hàng" ở `/pos-registers`; dialog con `/pos-registers/:id/floor` (khu và bàn, `api/pos-registers/{id}/floor`); trang "Bếp và tuỳ chọn món" `/pos-kitchen` (`api/pos-kitchen/stations|modifier-groups`); mục "Nhà hàng" ở `/pos-settings`; chi tiết đơn hiện phí phục vụ và bàn / số khách.
- **App.** Quầy nhà hàng mở `RestaurantScreen`: sơ đồ bàn (khu, bàn trống / có khách với thời gian, số khách, tiền, nhãn chờ CK / đã tạm tính / chưa gửi bếp; cột mang đi và giao hàng), rồi màn gọi món (danh mục, ô món dạng chữ vì CSP không cho ảnh từ server, món có biến thể gộp một ô, dialog chọn loại + tuỳ chọn + ghi chú + số lượng). Sơ đồ và đơn hỏi lại mỗi 5 giây để mọi máy cùng thấy. Mất mạng: vẫn ghi nháp, còn gửi bếp, đổi bàn, thanh toán bị khoá. Phiếu bếp và phiếu tạm tính vẽ như hoá đơn (luôn tiếng Việt); "Cài đặt máy > Máy in bếp" chọn máy in cho từng bếp, bếp chưa chọn thì in ở máy in hoá đơn. Lỗi máy in không làm hỏng việc gửi bếp: "Phiếu bếp đã gửi" in lại được.

## Risks / Trade-offs

- [Đổi transaction của `OrderService.CreateOrder` ảnh hưởng đơn online] → Chỉ đổi thành "mở khi chưa có". Test đường online hiện có giữ nguyên. Thêm test cho trường hợp lồng trong transaction POS và rollback khi giữ hàng thất bại.
- [`StockWarehouseId` làm đổi cách giữ hàng] → Null với mọi đơn hiện có và mọi đơn online, nên đường cũ không đổi. Monitor tồn kho (`IInventoryMonitor`) không cần sửa vì vẫn đi qua `IInventoryService`.
- [Giá trên máy lệch với server khi mất mạng] → Nút thanh toán bị khoá cho tới khi `Quote` mới về. Màn hình khách chỉ hiện tổng của `Quote`.
- [Tài khoản "Khách lẻ" làm sai báo cáo khách hàng] → Vai trò `guest` + `IsActive = false`. Danh sách khách của admin không lọc vai trò guest, nên `CustomerAdminService` loại riêng tài khoản này theo `UserName` cố định (`WalkInCustomer` trong Module.Core); khách tạo nhanh `pos-{guid}@pos.invalid` vẫn hiện. Có test cho cả lưới lẫn ô chọn khách.
- [Khách tạo nhanh không email khó gộp với tài khoản web sau này] → Chấp nhận cho v1. Gộp tài khoản là việc sau.
- [Thu ngân xác nhận "Đã nhận tiền" mà tiền chưa về] → Đó là giới hạn của cách xác nhận tay mà người dùng đã chọn. Báo cáo ca tách tổng VietQR và ghi mã giao dịch để kế toán đối soát với sao kê.
- [Khoá thiết bị bị lấy cắp khỏi máy tính] → Vẫn cần thêm mật khẩu thu ngân, và có 2FA nếu bật. Admin thu hồi thiết bị có hiệu lực ngay. Danh sách thiết bị hiện `LastSeenOn` và IP cuối.
- [Ký mã và notarize cần chứng chỉ trả phí] → Bản dev và nội bộ chạy chưa ký. Phát hành chính thức chờ chứng chỉ (Open Question 1).
- [WebKitGTK trên Linux chậm hoặc thiếu API] → v1 nhắm Windows là chính; Linux chỉ cần chạy được và in qua TCP/CUPS.
- [Máy quét gửi phím quá chậm nên bị coi là gõ tay] → Ngưỡng 35 ms chỉnh được trong cài đặt máy, và có ô quét riêng luôn dùng được.

## Migration Plan

1. Migration EF `AddPos`:
   - tạo các bảng `t_vibecommerce_pos_*`;
   - thêm `Order.SalesChannel` (mặc định 1) và `Order.StockWarehouseId` (FK tới warehouses, Restrict, có index).
2. Migrator seed tài khoản "Khách lẻ", các setting `Pos.*` ẩn, và chuỗi vi-VN cho các khoá mới.
3. Triển khai host POS mới và site Caddy. Các host cũ chỉ cần bản build mới (`Order` có cột mới).
4. Admin cấp `pos.sell` cho vai trò thu ngân, tạo máy, rồi ghép thiết bị.
5. Rollback: tắt unit `vibecommerce-posapi`. Các cột mới của `Order` vô hại với code cũ. Hạ migration chỉ khi chưa có đơn POS.

## Open Questions

1. Chứng chỉ ký mã Windows (OV/EV) và tài khoản Apple Developer dùng tên ai, ai giữ khoá ký updater. Không đổi thiết kế, chỉ chặn bước phát hành chính thức.
2. Mẫu máy in cụ thể cửa hàng sẽ dùng (Xprinter, Epson TM-T82…) để thử thực tế mật độ in raster và lệnh mở két (chân 2 hay chân 5).
3. Tên miền cho host POS trong production (`pos.<domain>` hay đường dẫn con của `api.<domain>`).

- **Phát hành thử (bổ sung lúc làm).** Tag `pos-v0.1.0-2` trên repo chưa có secret nào dựng đủ 9 bản cài nháp (Windows exe + msi, macOS arm64 + x64 dmg và app.tar.gz, Linux deb + rpm + AppImage). Lần đầu hai bản macOS hỏng vì secret Apple rỗng vẫn được truyền vào làm biến môi trường (Tauri coi là có chứng chỉ): workflow giờ chỉ đưa các secret ký có giá trị vào `GITHUB_ENV`. Bản cài Windows MSI chỉ nhận đuôi phiên bản là số, nên tag thử phải là `pos-vX.Y.Z-N`. Việc ký và kiểm chữ ký bản cập nhật đã thử trên máy bằng khoá thử (bản cũ cài bản mới, gói sửa chữ ký bị từ chối); CI chưa chạy với khoá updater thật.
