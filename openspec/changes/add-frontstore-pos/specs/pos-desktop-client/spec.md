# Spec Delta

## Purpose

Ứng dụng máy bán hàng chạy trên máy tính tại quầy (Windows, macOS, Linux). Ứng dụng nối với host POS, chịu được rớt mạng ngắn mà không mất giỏ hay tạo đơn trùng, và điều khiển máy in hoá đơn, két tiền, máy quét mã vạch và màn hình cho khách.

## ADDED Requirements

### Requirement: Cài đặt đa nền tảng và cập nhật tự động
Ứng dụng SHALL có bản cài cho Windows 10+ (x64), macOS 13+ (Apple Silicon và Intel) và Linux x64 (AppImage, deb). Ứng dụng kiểm tra bản mới khi khởi động và sau mỗi lần đóng ca. Chỉ cài bản có chữ ký hợp lệ, và không bao giờ tự cập nhật giữa lúc đang có giỏ hàng hay đơn chờ thanh toán.

#### Scenario: Có bản mới khi đóng ca
- **GIVEN** máy chủ phát hành có bản mới đã ký
- **WHEN** thu ngân đóng ca
- **THEN** ứng dụng đề nghị cập nhật và khởi động lại

#### Scenario: Bản cập nhật sai chữ ký
- **WHEN** gói cập nhật tải về không khớp chữ ký
- **THEN** ứng dụng không cài và tiếp tục dùng bản hiện tại

### Requirement: Ghép máy lần đầu
Lần chạy đầu tiên (hoặc sau khi thiết bị bị thu hồi), ứng dụng SHALL hiện màn hình ghép máy: địa chỉ máy chủ POS (chỉ https, trừ `localhost` khi phát triển) và mã ghép. Khoá thiết bị được lưu trong kho bí mật của hệ điều hành, không lưu ở tệp thường hay bộ nhớ của trang web.

#### Scenario: Ghép xong
- **WHEN** thu ngân nhập địa chỉ máy chủ và mã ghép hợp lệ
- **THEN** ứng dụng hiện tên máy bán hàng và kho, rồi chuyển sang màn hình đăng nhập thu ngân

#### Scenario: Địa chỉ http
- **WHEN** thu ngân nhập địa chỉ máy chủ `http://pos.shop.vn`
- **THEN** ứng dụng từ chối và yêu cầu https

### Requirement: Danh mục lưu trên máy
Ứng dụng SHALL lưu danh mục bán được của máy bán hàng trên máy tính. Ứng dụng tải toàn bộ khi mở ca, tải phần thay đổi vài phút một lần khi có mạng, và tra mã quét trong danh mục này trước. Mã không có trong danh mục thì hỏi server. Giá trong danh mục chỉ để hiển thị; tổng tiền thu là số server tính.

#### Scenario: Quét khi mạng chậm
- **GIVEN** danh mục đã được tải
- **WHEN** thu ngân quét một mã có trong danh mục
- **THEN** sản phẩm vào giỏ ngay, không chờ server

#### Scenario: Mã mới chưa có trong danh mục
- **GIVEN** quản lý vừa thêm sản phẩm sau lần đồng bộ cuối
- **WHEN** thu ngân quét mã của sản phẩm đó khi có mạng
- **THEN** ứng dụng hỏi server, thêm sản phẩm vào giỏ và vào danh mục trên máy

### Requirement: Mất mạng ngắn không mất giỏ và không thu tiền
Khi mất kết nối tới host POS, ứng dụng SHALL hiện rõ trạng thái mất mạng, vẫn cho quét và sửa giỏ từ danh mục trên máy, và khoá nút thanh toán. Giỏ đang lập được giữ qua lần tắt mở ứng dụng. Lệnh bán đã gửi mà chưa có câu trả lời được gửi lại với cùng mã khi có mạng. Trong lúc đó ứng dụng không cho lập lệnh bán mới.

#### Scenario: Mất mạng giữa lúc lập giỏ
- **GIVEN** giỏ có 3 dòng
- **WHEN** mạng mất
- **THEN** ứng dụng hiện "Mất kết nối", vẫn quét thêm được sản phẩm có trong danh mục
- **AND** nút thanh toán bị khoá cho tới khi có mạng và server tính lại tổng

#### Scenario: Không chắc đơn đã tạo
- **GIVEN** ứng dụng đã gửi lệnh bán tiền mặt và mất mạng trước khi nhận câu trả lời
- **WHEN** mạng có lại
- **THEN** ứng dụng tự gửi lại lệnh đó với cùng mã, hiện kết quả và in hoá đơn đúng một lần

#### Scenario: Ứng dụng bị tắt giữa chừng
- **GIVEN** giỏ có 3 dòng chưa thanh toán
- **WHEN** máy tính khởi động lại và thu ngân mở lại ứng dụng
- **THEN** giỏ vẫn còn 3 dòng đó

### Requirement: Máy quét mã vạch kiểu bàn phím
Ứng dụng SHALL nhận mã từ máy quét giả lập bàn phím: một chuỗi ký tự gõ rất nhanh kết thúc bằng Enter, ở bất cứ đâu trên màn hình bán hàng trừ khi đang gõ vào một ô nhập khác. Mỗi lần quét thêm một sản phẩm, hoặc tăng số lượng dòng đã có. Không tìm thấy thì báo lỗi bằng âm thanh và thông báo.

#### Scenario: Quét hai lần cùng sản phẩm
- **WHEN** thu ngân quét cùng một mã hai lần
- **THEN** giỏ có một dòng sản phẩm đó với số lượng 2

#### Scenario: Đang gõ ghi chú
- **GIVEN** con trỏ đang ở ô tìm khách hàng
- **WHEN** máy quét gửi một mã
- **THEN** mã đi vào ô tìm khách, giỏ không đổi

### Requirement: In hoá đơn và mở két
Ứng dụng SHALL in hoá đơn ra máy in nhiệt ESC/POS khổ 58 mm hoặc 80 mm, nối qua mạng LAN (cổng 9100) hoặc qua hàng in của hệ điều hành (USB). Hoá đơn in dạng ảnh nên đủ dấu tiếng Việt, logo cửa hàng và mã QR. Két tiền mở bằng lệnh qua máy in khi thu tiền mặt. Máy in được cài cho từng máy tính, có nút in thử. In lỗi thì không làm hỏng đơn đã bán.

#### Scenario: In hoá đơn tiền mặt
- **WHEN** một đơn tiền mặt được tạo
- **THEN** máy in in hoá đơn có dấu tiếng Việt đúng, rồi cắt giấy
- **AND** két tiền mở

#### Scenario: Máy in hết giấy
- **GIVEN** máy in không phản hồi
- **WHEN** một đơn được thanh toán
- **THEN** đơn vẫn được ghi nhận
- **AND** ứng dụng báo lỗi in và cho "In lại" khi máy in sẵn sàng

#### Scenario: Mở két không bán
- **WHEN** thu ngân bấm "Mở két"
- **THEN** két mở và lần mở đó được ghi vào ca với tên thu ngân

### Requirement: Màn hình cho khách
Khi máy tính có màn hình thứ hai, ứng dụng SHALL mở một cửa sổ toàn màn hình trên đó cho khách xem: các dòng trong giỏ, giảm giá và tổng cần trả cập nhật theo giỏ, mã VietQR cùng số tiền khi chuyển khoản, và lời cảm ơn kèm tiền thối khi xong. Màn hình chính chọn được màn hình nào dành cho khách, hoặc tắt tính năng này.

#### Scenario: Khách xem mã QR
- **GIVEN** máy tính có hai màn hình và màn hình cho khách đang bật
- **WHEN** thu ngân chọn chuyển khoản
- **THEN** màn hình cho khách hiện mã VietQR, tên người nhận và số tiền

#### Scenario: Chỉ có một màn hình
- **WHEN** ứng dụng chạy trên máy chỉ có một màn hình
- **THEN** không mở cửa sổ cho khách, và mã VietQR hiện trên màn hình chính

### Requirement: Giao diện theo ngôn ngữ và bàn phím
Ứng dụng SHALL có giao diện tiếng Việt và tiếng Anh, chọn trong cài đặt của máy. Các thao tác chính có phím tắt: tìm sản phẩm, thanh toán tiền mặt, chuyển khoản, huỷ giỏ, in lại. Ứng dụng dùng được hoàn toàn trên màn hình cảm ứng, với vùng bấm không nhỏ hơn 44 px.

#### Scenario: Thanh toán bằng phím tắt
- **GIVEN** giỏ có hàng và đang có mạng
- **WHEN** thu ngân bấm phím tắt thanh toán tiền mặt
- **THEN** hộp nhập tiền khách đưa mở ra, có sẵn các mệnh giá gợi ý
