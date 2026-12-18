# Spec Delta

## Purpose

Ca bán hàng của một máy bán hàng. Ca theo dõi tiền mặt trong két từ lúc mở đến lúc đóng, để cửa hàng biết thu ngân giao lại đủ tiền hay chênh bao nhiêu và đã bán được gì trong ca.

## ADDED Requirements

### Requirement: Mở ca với tiền đầu ca
Thu ngân SHALL mở ca trước khi bán, nhập số tiền mặt có sẵn trong két. Mỗi máy bán hàng chỉ có một ca mở tại một thời điểm. Ca thuộc thu ngân đã mở nó, và chỉ thu ngân đó bán được trong ca.

#### Scenario: Mở ca
- **GIVEN** máy `Q1` chưa có ca mở
- **WHEN** thu ngân An mở ca với tiền đầu ca 1.000.000 ₫
- **THEN** ca được ghi nhận với máy `Q1`, thu ngân An, giờ mở và tiền đầu ca 1.000.000 ₫

#### Scenario: Máy đã có ca mở của người khác
- **GIVEN** máy `Q1` đang có ca mở của thu ngân An
- **WHEN** thu ngân Bình đăng nhập vào máy `Q1`
- **THEN** Bình thấy thông báo ca của An đang mở và không bán được
- **AND** Bình không mở được ca mới cho tới khi ca của An được đóng

#### Scenario: Bán khi chưa mở ca
- **WHEN** thiết bị gửi lệnh bán khi máy không có ca mở của thu ngân đang đăng nhập
- **THEN** hệ thống từ chối với mã `pos-shift-not-open`

### Requirement: Thu chi tiền mặt trong ca
Thu ngân SHALL ghi được các khoản bỏ tiền vào két và lấy tiền ra khỏi két trong ca đang mở. Mỗi khoản có số tiền dương và lý do bắt buộc. Khoản đã ghi không sửa hay xoá được; nhầm thì ghi một khoản ngược lại.

#### Scenario: Chi tiền mua đá
- **WHEN** thu ngân ghi khoản chi 50.000 ₫, lý do "Mua đá"
- **THEN** khoản chi xuất hiện trong ca với người ghi và giờ ghi
- **AND** tiền mặt dự kiến của ca giảm 50.000 ₫

#### Scenario: Thiếu lý do
- **WHEN** thu ngân ghi một khoản thu hoặc chi không có lý do
- **THEN** hệ thống từ chối lưu

### Requirement: Đóng ca với tiền đếm thực tế
Thu ngân của ca, hoặc người có `pos.manage`, SHALL đóng ca bằng cách nhập tiền mặt đếm được. Hệ thống ghi tiền dự kiến (đầu ca + tiền mặt bán được + thu − chi) và chênh lệch (đếm được − dự kiến). Lệch khác 0 thì bắt buộc ghi chú. Ca không đóng được khi còn đơn VietQR đang chờ thanh toán. Ca đã đóng thì không sửa được.

#### Scenario: Đóng ca đủ tiền
- **GIVEN** ca có tiền đầu ca 1.000.000 ₫, bán tiền mặt 2.350.000 ₫, chi 50.000 ₫
- **WHEN** thu ngân đóng ca với tiền đếm được 3.300.000 ₫
- **THEN** ca đóng với tiền dự kiến 3.300.000 ₫ và chênh lệch 0 ₫

#### Scenario: Đóng ca thiếu tiền
- **GIVEN** tiền dự kiến của ca là 3.300.000 ₫
- **WHEN** thu ngân nhập tiền đếm được 3.250.000 ₫ mà không ghi chú
- **THEN** hệ thống yêu cầu ghi chú cho khoản lệch −50.000 ₫
- **WHEN** thu ngân thêm ghi chú và đóng ca
- **THEN** ca đóng với chênh lệch −50.000 ₫ và ghi chú đó

#### Scenario: Còn đơn VietQR chờ thanh toán
- **GIVEN** ca có một đơn VietQR đang chờ thanh toán
- **WHEN** thu ngân đóng ca
- **THEN** hệ thống từ chối với mã `pos-shift-has-pending-payments` và chỉ ra đơn đó

#### Scenario: Quản lý đóng hộ ca bị bỏ quên
- **GIVEN** thu ngân An về mà chưa đóng ca trên máy `Q1`
- **WHEN** quản lý có `pos.manage` đóng ca đó trong trang quản trị với tiền đếm được
- **THEN** ca đóng, ghi người đóng là quản lý, và máy `Q1` mở được ca mới

### Requirement: Báo cáo ca
Hệ thống SHALL cung cấp báo cáo cho mỗi ca: máy, thu ngân, giờ mở/đóng, số đơn, doanh thu theo phương thức thanh toán, tổng giảm giá, các khoản thu/chi, tiền dự kiến, tiền đếm được và chênh lệch. Ứng dụng POS in được báo cáo ra máy in hoá đơn khi đóng ca. Trang quản trị liệt kê và lọc ca theo máy, thu ngân, ngày và trạng thái lệch.

#### Scenario: In báo cáo khi đóng ca
- **WHEN** thu ngân đóng ca trên ứng dụng POS
- **THEN** ứng dụng in báo cáo ca với tổng tiền mặt, tổng VietQR, số đơn và chênh lệch

#### Scenario: Lọc các ca bị lệch tiền
- **WHEN** quản lý lọc danh sách ca với "Có chênh lệch" trong 30 ngày qua
- **THEN** danh sách chỉ gồm các ca đã đóng có chênh lệch khác 0
