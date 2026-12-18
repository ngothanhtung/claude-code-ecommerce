# media-library Specification

## Purpose

Thư viện ảnh nội dung của trang quản trị: nhân viên chèn ảnh vào nội dung qua trình soạn thảo, xem ảnh của thư viện, và ảnh đã chèn hiển thị đúng trên storefront ở mọi cỡ màn hình.

## Requirements

### Requirement: Ảnh trong nội dung co theo khung trên storefront
Storefront dựng bằng theme Razor SHALL hiển thị mọi ảnh trong nội dung từ trình soạn thảo (trang CMS, widget, mô tả, tin tức, điều khoản…) không rộng hơn khung chứa và giữ đúng tỉ lệ, ở mọi theme, kể cả khi view in HTML không có lớp trình bày riêng.

#### Scenario: Trang CMS trên điện thoại ở theme không có view trang riêng
- **GIVEN** cửa hàng dùng theme GreenStore hoặc FashionStore
- **AND** thân một trang CMS có ảnh đặt rộng 1200px
- **WHEN** khách mở trang đó trên màn hình rộng 390px
- **THEN** ảnh co vừa bề rộng cột nội dung, chiều cao giảm theo tỉ lệ
- **AND** trang không có thanh cuộn ngang

#### Scenario: Ảnh trong widget "Khối nội dung"
- **WHEN** một HtmlWidget có ảnh rộng hơn vùng widget được hiển thị trên storefront
- **THEN** ảnh co vừa vùng widget và không méo

#### Scenario: Ảnh nhỏ hơn khung giữ nguyên cỡ
- **WHEN** nội dung có ảnh đặt rộng 300px trong một cột rộng 800px
- **THEN** ảnh hiển thị rộng 300px, không bị kéo giãn

#### Scenario: Giỏ hàng trên điện thoại
- **GIVEN** cửa hàng dùng theme GreenStore hoặc FashionStore và giỏ có sản phẩm
- **WHEN** khách mở giỏ hàng trên màn hình rộng 390px
- **THEN** mỗi sản phẩm hiện ảnh nhỏ bên trái, tên, giá và số lượng xếp dọc bên cạnh, nút xoá ở góc
- **AND** trang không có thanh cuộn ngang

#### Scenario: Ảnh có kích thước do theme đặt
- **WHEN** theme đặt kích thước riêng cho một ảnh (ví dụ biểu tượng 44px của widget SpaceBar, ảnh trong giỏ hàng, ô bản đồ vận đơn)
- **THEN** ảnh đó vẫn hiển thị đúng kích thước theme đặt

### Requirement: Ảnh chèn qua trình soạn thảo chỉ lưu chiều rộng
Khi nhân viên đổi cỡ ảnh trong trình soạn thảo, HTML lưu lại SHALL chỉ ghi chiều rộng của ảnh, không bao giờ ghi chiều cao, để ảnh luôn co theo tỉ lệ ở mọi nơi hiển thị HTML đó (storefront, client headless).

#### Scenario: Kéo góc để đổi cỡ ảnh
- **WHEN** nhân viên kéo góc một ảnh trong trình soạn thảo xuống rộng 480px rồi lưu
- **THEN** thẻ ảnh trong HTML đã lưu có `width="480"`
- **AND** không có thuộc tính `height`

#### Scenario: Ảnh chưa đổi cỡ
- **WHEN** nhân viên chèn một ảnh từ thư viện mà không đổi cỡ rồi lưu
- **THEN** thẻ ảnh trong HTML đã lưu không có `width` hay `height`

#### Scenario: Nạp HTML có sẵn chiều cao
- **GIVEN** HTML đã lưu có thẻ ảnh mang cả `width` và `height`
- **WHEN** nhân viên mở nội dung đó trong trình soạn thảo rồi lưu lại
- **THEN** HTML lưu lại chỉ còn `width`

### Requirement: Xem một ảnh của thư viện
Trang quản trị SHALL cho xem một ảnh của thư viện ở cỡ lớn trong hộp thoại khi nhân viên bấm vào ảnh đó, và hộp thoại SHALL luôn hiện đúng ảnh đã bấm, không chuyển sang ảnh khác.

#### Scenario: Bấm ảnh trên trang thư viện
- **WHEN** nhân viên bấm một ảnh (hoặc nút "Xem ảnh") trên trang Thư viện ảnh
- **THEN** hộp thoại mở ra, hiện ảnh đó co vừa màn hình cùng tên, kích thước thật (px), dung lượng và nguồn

#### Scenario: Xem ảnh khi đang chọn ảnh cho trình soạn thảo
- **WHEN** nhân viên bấm "Xem ảnh" trên một ảnh trong hộp thoại chọn ảnh của trình soạn thảo
- **THEN** hộp thoại xem ảnh mở chồng lên, hiện đúng ảnh đó
- **AND** bấm vào ảnh nhỏ trong lưới vẫn là chọn ảnh, không mở hộp thoại xem

#### Scenario: Danh sách đổi trong lúc đang xem
- **GIVEN** hộp thoại xem ảnh đang mở ảnh "A"
- **WHEN** danh sách ảnh phía sau thay đổi (ví dụ có ảnh mới được tải lên và danh sách quay về trang 1)
- **THEN** hộp thoại vẫn hiện ảnh "A"

#### Scenario: Thả tệp vào hộp thoại xem ảnh
- **WHEN** nhân viên thả một tệp ảnh vào hộp thoại xem ảnh
- **THEN** không có ảnh nào được tải lên và trình duyệt không mở tệp đó
- **AND** thả tệp vào lưới ảnh (trang Thư viện ảnh hoặc hộp thoại chọn ảnh) tải lên đúng một lần

#### Scenario: Không chuyển sang ảnh khác
- **WHEN** hộp thoại xem ảnh đang mở và nhân viên nhấn phím mũi tên hoặc vuốt ngang
- **THEN** ảnh đang xem không đổi, và hộp thoại không có nút trước/sau hay dải ảnh nhỏ

### Requirement: Công cụ trong hộp thoại xem ảnh
Hộp thoại xem ảnh SHALL cho phóng to ảnh về cỡ thật, mở ảnh gốc ở tab mới, và đưa ra các thao tác hợp với chỗ đang mở: sao chép đường dẫn; chọn/bỏ chọn khi đang chọn ảnh cho trình soạn thảo; sửa và xoá cho người có quyền quản lý thư viện.

#### Scenario: Phóng to cỡ thật
- **WHEN** nhân viên bật "Phóng to 100%" hoặc bấm vào ảnh
- **THEN** ảnh hiện ở cỡ thật và cuộn được để xem chi tiết
- **AND** bấm lần nữa thì ảnh co vừa màn hình trở lại

#### Scenario: Chọn ảnh từ hộp thoại xem
- **GIVEN** hộp thoại xem được mở từ hộp thoại chọn ảnh của trình soạn thảo
- **WHEN** nhân viên bấm "Chọn ảnh"
- **THEN** ảnh đó được đánh dấu đã chọn trong lưới và nút đổi thành "Bỏ chọn"

#### Scenario: Sửa hoặc xoá từ hộp thoại xem
- **GIVEN** nhân viên có quyền quản lý thư viện ảnh
- **WHEN** nhân viên bấm "Sửa thông tin" hoặc "Xoá khỏi thư viện" trong hộp thoại xem
- **THEN** hộp thoại xem đóng lại và hộp thoại sửa (hoặc xác nhận xoá) của đúng ảnh đó mở ra

#### Scenario: Không có quyền quản lý
- **GIVEN** nhân viên không có quyền quản lý thư viện ảnh
- **WHEN** nhân viên mở hộp thoại xem ảnh trên trang Thư viện ảnh
- **THEN** không có nút sửa hay xoá, nhưng vẫn có sao chép đường dẫn và mở ảnh gốc
