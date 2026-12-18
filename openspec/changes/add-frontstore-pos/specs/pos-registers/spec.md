# Spec Delta

## Purpose

Máy bán hàng tại quầy: mỗi máy gắn với một kho, chỉ máy tính đã được ghép mới gọi được API bán hàng, và chỉ nhân viên có quyền bán tại quầy mới đăng nhập được vào đó.

## ADDED Requirements

### Requirement: Quản lý máy bán hàng
Nhân viên có quyền `pos.manage` SHALL tạo, sửa và ngừng dùng máy bán hàng. Mỗi máy có tên, mã ngắn duy nhất và một kho đang hoạt động. Máy đã ngừng dùng thì không ghép thiết bị, không mở ca và không bán được. Máy đã có đơn hoặc ca thì không xoá được, chỉ ngừng dùng.

#### Scenario: Tạo máy bán hàng
- **WHEN** quản lý tạo máy "Quầy 1", mã `Q1`, kho "Cửa hàng Quận 1"
- **THEN** máy xuất hiện trong danh sách máy bán hàng ở trạng thái đang dùng, chưa có thiết bị

#### Scenario: Mã máy trùng
- **GIVEN** đã có máy mã `Q1`
- **WHEN** quản lý tạo máy khác với mã `q1`
- **THEN** hệ thống từ chối với thông báo mã đã được dùng

#### Scenario: Kho không hoạt động
- **WHEN** quản lý chọn một kho đã tắt cho máy bán hàng
- **THEN** hệ thống từ chối lưu

#### Scenario: Ngừng dùng máy đang có ca mở
- **GIVEN** máy `Q1` đang có ca mở
- **WHEN** quản lý ngừng dùng máy `Q1`
- **THEN** hệ thống từ chối và yêu cầu đóng ca trước

#### Scenario: Xoá máy đã có đơn
- **GIVEN** máy `Q1` đã có đơn bán
- **WHEN** quản lý xoá máy `Q1`
- **THEN** hệ thống từ chối và gợi ý ngừng dùng máy

### Requirement: Ghép thiết bị bằng mã một lần
Quản lý SHALL tạo được mã ghép cho một máy bán hàng: 8 ký tự, dùng một lần, hết hạn sau 10 phút. Ứng dụng POS gửi mã kèm địa chỉ máy chủ và tên thiết bị để nhận khoá thiết bị. Server chỉ giữ bản băm của khoá, và khoá chỉ được trả về một lần. Mã mới làm mã cũ của máy đó hết hiệu lực.

#### Scenario: Ghép thành công
- **GIVEN** quản lý vừa tạo mã ghép cho máy `Q1`
- **WHEN** ứng dụng gửi mã đó cùng tên thiết bị "PC-QUAY-1" trong 10 phút
- **THEN** ứng dụng nhận về mã thiết bị và khoá thiết bị
- **AND** trang quản trị thấy thiết bị "PC-QUAY-1" của máy `Q1` cùng thời điểm ghép

#### Scenario: Mã đã dùng hoặc hết hạn
- **WHEN** ứng dụng gửi một mã đã dùng, đã hết hạn hoặc không tồn tại
- **THEN** hệ thống trả lỗi "mã ghép không hợp lệ" và không tạo thiết bị

#### Scenario: Đoán mã liên tục
- **WHEN** một địa chỉ IP gửi hơn 5 lần ghép trong một phút
- **THEN** các lần sau bị từ chối với mã 429

### Requirement: Mọi lệnh POS cần thiết bị hợp lệ
Mọi endpoint của host POS, trừ ghép thiết bị và kiểm tra tình trạng, SHALL yêu cầu khoá của một thiết bị chưa bị thu hồi, thuộc một máy đang dùng. Máy bán hàng của lệnh luôn lấy từ thiết bị, không bao giờ lấy từ dữ liệu client gửi lên.

#### Scenario: Thiếu hoặc sai khoá thiết bị
- **WHEN** một request đến host POS không có khoá thiết bị, hoặc có khoá sai
- **THEN** hệ thống trả 401 với mã `device-not-paired`

#### Scenario: Thu hồi thiết bị
- **GIVEN** thiết bị "PC-QUAY-1" đang bán hàng
- **WHEN** quản lý thu hồi thiết bị đó
- **THEN** request kế tiếp của thiết bị bị trả 401 `device-not-paired`, kể cả khi thu ngân còn token hợp lệ
- **AND** ứng dụng quay về màn hình ghép máy

#### Scenario: Thiết bị gửi id máy khác
- **WHEN** thiết bị của máy `Q1` gửi lệnh bán có ghi id của máy `Q2`
- **THEN** đơn vẫn thuộc máy `Q1`

### Requirement: Thu ngân đăng nhập vào máy bán hàng
Host POS SHALL chỉ cho đăng nhập tài khoản nhân viên đang hoạt động và có quyền `pos.sell`, bằng email và mật khẩu, và mã 2FA khi tài khoản đã bật. Đăng nhập trả về access token và refresh token. Khách hàng, người bán và người giao hàng đều nhận cùng câu trả lời như sai mật khẩu. Host áp dụng khoá tài khoản sau nhiều lần sai và giới hạn tần suất đăng nhập.

#### Scenario: Thu ngân đăng nhập
- **GIVEN** nhân viên `thu.ngan@shop.vn` có vai trò mang quyền `pos.sell`
- **WHEN** họ đăng nhập trên thiết bị đã ghép
- **THEN** họ nhận token và thấy màn hình bán hàng của máy

#### Scenario: Nhân viên không có quyền bán tại quầy
- **WHEN** một nhân viên không có `pos.sell` đăng nhập đúng mật khẩu
- **THEN** hệ thống từ chối với mã `pos-permission-required`

#### Scenario: Tài khoản khách hàng
- **WHEN** một tài khoản khách hàng đăng nhập vào host POS
- **THEN** hệ thống trả lỗi giống như sai mật khẩu

#### Scenario: Tài khoản bật 2FA
- **GIVEN** nhân viên đã bật xác thực hai bước
- **WHEN** họ nhập đúng mật khẩu
- **THEN** hệ thống yêu cầu mã 2FA hoặc mã khôi phục trước khi cấp token

#### Scenario: Nhân viên bị khoá giữa ca
- **GIVEN** thu ngân đang đăng nhập
- **WHEN** quản lý khoá tài khoản đó hoặc gỡ quyền `pos.sell`
- **THEN** lệnh kế tiếp của thu ngân bị từ chối chậm nhất khi access token hết hạn (≤ 15 phút)
- **AND** không làm mới token được nữa

### Requirement: Quyền của tính năng bán tại quầy
Hệ thống SHALL khai báo các quyền `pos.view` (xem máy, ca, báo cáo), `pos.manage` (máy, thiết bị, cài đặt POS; bao gồm `pos.view`) và `pos.sell` (đăng nhập máy bán hàng, mở và đóng ca của mình, bán). Các quyền này hiện trong ma trận vai trò của trang quản trị. Vai trò admin có tất cả các quyền đó.

#### Scenario: Cấp quyền bán tại quầy
- **WHEN** quản trị viên cấp `pos.sell` cho vai trò "Thu ngân"
- **THEN** nhân viên mang vai trò đó đăng nhập được vào máy bán hàng
- **AND** không thấy các trang quản trị POS nếu không có `pos.view`
