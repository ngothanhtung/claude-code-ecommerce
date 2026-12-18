# Spec Delta

## Purpose

Thanh toán tại quầy. Mỗi đơn POS được trả bằng tiền mặt hoặc bằng chuyển khoản VietQR. Mỗi khoản thu thành một bản ghi thanh toán của đơn, để doanh thu theo phương thức và tiền mặt của ca luôn khớp với đơn hàng.

## ADDED Requirements

### Requirement: Thanh toán tiền mặt
Thu ngân SHALL thu tiền mặt bằng cách nhập số tiền khách đưa. Số này không được nhỏ hơn tổng cần trả. Hệ thống tạo đơn, ghi một khoản thanh toán thành công "Tiền mặt tại quầy" bằng đúng tổng đơn, chuyển đơn sang Hoàn tất và trả về tiền thối. Tiền mặt của ca tăng đúng bằng tổng đơn.

#### Scenario: Khách đưa dư
- **GIVEN** tổng cần trả 360.000 ₫
- **WHEN** thu ngân nhập khách đưa 500.000 ₫ và xác nhận
- **THEN** đơn ở trạng thái Hoàn tất với một khoản thanh toán tiền mặt 360.000 ₫
- **AND** máy hiện tiền thối 140.000 ₫ và mở két

#### Scenario: Khách đưa thiếu
- **WHEN** thu ngân nhập khách đưa 300.000 ₫ cho tổng 360.000 ₫
- **THEN** hệ thống từ chối với mã `pos-cash-insufficient` và không tạo đơn

### Requirement: Mã VietQR cho chuyển khoản
Khi thu ngân chọn chuyển khoản, host POS SHALL tạo đơn ở trạng thái chờ thanh toán (hàng được giữ ở kho của máy) và trả về chuỗi VietQR theo chuẩn NAPAS/EMVCo. Chuỗi chứa mã BIN ngân hàng, số tài khoản và tên tài khoản trong cài đặt POS, số tiền bằng tổng đơn, và nội dung chuyển khoản gồm tiền tố cài đặt và số đơn (không dấu, tối đa 25 ký tự). Khi chưa cài tài khoản VietQR thì phương thức này không dùng được.

#### Scenario: Hiện mã QR
- **GIVEN** cài đặt POS có ngân hàng BIN `970436`, tài khoản `0123456789`, tiền tố nội dung `VIBE`
- **WHEN** thu ngân chọn chuyển khoản cho đơn 360.000 ₫ và đơn được tạo với số 1052
- **THEN** máy nhận chuỗi VietQR có tài khoản đó, số tiền 360000 và nội dung `VIBE 1052`
- **AND** ứng dụng ngân hàng quét mã thấy đúng người nhận, số tiền và nội dung

#### Scenario: Chưa cài tài khoản nhận tiền
- **GIVEN** cài đặt POS chưa có tài khoản VietQR
- **WHEN** thu ngân xem các phương thức thanh toán
- **THEN** chỉ có tiền mặt

### Requirement: Xác nhận chuyển khoản bằng tay
Thu ngân SHALL xác nhận "Đã nhận tiền" cho một đơn VietQR đang chờ thanh toán, sau khi tự kiểm tra tiền đã về (có thể nhập mã giao dịch ngân hàng). Hệ thống ghi một khoản thanh toán thành công "VietQR" bằng tổng đơn, chuyển đơn sang Hoàn tất và xuất kho. Xác nhận hai lần chỉ ghi một khoản. Hệ thống không tự đối soát với ngân hàng.

#### Scenario: Khách đã chuyển khoản
- **GIVEN** đơn 1052 đang chờ thanh toán VietQR
- **WHEN** thu ngân bấm "Đã nhận tiền" và nhập mã giao dịch `FT2635012345`
- **THEN** đơn Hoàn tất với một khoản thanh toán VietQR 360.000 ₫, mã giao dịch `FT2635012345`
- **AND** hàng được xuất khỏi kho của máy và máy in hoá đơn

#### Scenario: Bấm xác nhận hai lần
- **WHEN** lệnh "Đã nhận tiền" của cùng một đơn được gửi hai lần
- **THEN** đơn chỉ có một khoản thanh toán

### Requirement: Huỷ chuyển khoản chưa trả
Thu ngân SHALL huỷ được một đơn VietQR đang chờ thanh toán khi khách không chuyển khoản hoặc đổi sang trả tiền mặt. Đơn chuyển sang Đã huỷ và hàng giữ được trả lại kho. Đơn đã thanh toán thì không huỷ được ở máy bán hàng.

#### Scenario: Khách đổi ý trả tiền mặt
- **GIVEN** đơn 1052 đang chờ thanh toán VietQR
- **WHEN** thu ngân huỷ chuyển khoản
- **THEN** đơn 1052 ở trạng thái Đã huỷ và kho của máy không còn giữ hàng cho đơn đó
- **AND** máy giữ nguyên giỏ để thu ngân thanh toán lại bằng tiền mặt thành một đơn mới

#### Scenario: Huỷ đơn đã thanh toán
- **WHEN** thiết bị gửi lệnh huỷ cho một đơn tại quầy đã thanh toán
- **THEN** hệ thống từ chối với mã `pos-order-already-paid`

### Requirement: Cài đặt thanh toán và hoá đơn POS
Người có `pos.manage` SHALL sửa cài đặt POS trong trang quản trị: tài khoản VietQR (ngân hàng chọn từ danh sách NAPAS, số tài khoản, tên chủ tài khoản không dấu, tiền tố nội dung), dòng đầu và dòng cuối hoá đơn, mã số thuế in trên hoá đơn. Thay đổi áp dụng cho lệnh kế tiếp của mọi máy, không cần khởi động lại.

#### Scenario: Đổi tài khoản nhận tiền
- **WHEN** quản lý đổi số tài khoản VietQR
- **THEN** mã QR tạo sau đó dùng số tài khoản mới

#### Scenario: Tên tài khoản có dấu
- **WHEN** quản lý nhập tên chủ tài khoản "Nguyễn Văn A"
- **THEN** hệ thống lưu thành `NGUYEN VAN A`
