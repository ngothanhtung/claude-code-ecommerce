# Spec Delta

## Purpose

Bán hàng tại quầy qua máy bán hàng. Đơn POS là đơn hàng thật của hệ thống: giá, thuế và khuyến mãi tính như cửa hàng online, hàng xuất từ kho của máy, và đơn hiện trong trang quản trị, báo cáo và sổ kho cùng chỗ với đơn online.

## ADDED Requirements

### Requirement: Tra sản phẩm theo mã
Host POS SHALL tìm một sản phẩm bán được theo mã quét hoặc gõ vào. Thứ tự: khớp đúng GTIN, rồi SKU không phân biệt hoa thường. Sản phẩm bán được là sản phẩm đã đăng của chính cửa hàng (không thuộc người bán), không phải sản phẩm cha có biến thể và không phải thẻ quà tặng. Kết quả có giá bán hiện tại và số lượng còn bán được ở kho của máy.

#### Scenario: Quét mã GTIN
- **GIVEN** biến thể "Áo thun – M" có GTIN `8934567000017`
- **WHEN** thu ngân quét `8934567000017`
- **THEN** hệ thống trả về biến thể đó với giá bán hiện tại và tồn còn bán được ở kho của máy

#### Scenario: Gõ SKU chữ thường
- **WHEN** thu ngân gõ `ao-thun-m` cho sản phẩm có SKU `AO-THUN-M`
- **THEN** hệ thống trả về sản phẩm đó

#### Scenario: Mã của sản phẩm cha có biến thể
- **WHEN** mã khớp một sản phẩm có biến thể
- **THEN** hệ thống trả về danh sách biến thể bán được của nó để thu ngân chọn, không trả về sản phẩm cha như một dòng bán

#### Scenario: Không tìm thấy
- **WHEN** mã không khớp sản phẩm bán được nào
- **THEN** hệ thống trả 404 với mã `pos-product-not-found`

### Requirement: Dữ liệu danh mục cho máy bán hàng
Host POS SHALL cung cấp danh mục bán được cho máy bán hàng: id, tên theo ngôn ngữ mặc định, SKU, GTIN, giá, giá khuyến mãi và thời hạn của nó, ảnh nhỏ, tồn còn bán được ở kho của máy. Có thể tải toàn bộ, hoặc tải phần thay đổi kể từ một mốc (gồm cả id các sản phẩm không còn bán được).

#### Scenario: Đồng bộ phần thay đổi
- **GIVEN** máy đã tải danh mục lúc 08:00
- **WHEN** quản lý sửa giá một sản phẩm và ẩn một sản phẩm khác lúc 09:00, rồi máy hỏi phần thay đổi kể từ 08:00
- **THEN** kết quả có sản phẩm đã sửa với giá mới và id của sản phẩm đã ẩn trong danh sách bị gỡ

### Requirement: Server tính tiền đơn tại quầy
Trước khi thanh toán, host POS SHALL tính đơn từ các dòng (sản phẩm, số lượng), khách và mã giảm giá tuỳ chọn, bằng cùng quy tắc với checkout online: giá bán, thuế theo địa chỉ kho, khuyến mãi tự động và mã giảm giá, phí giao hàng 0. Kết quả có từng dòng, tạm tính, giảm giá kèm tên, thuế và tổng cần trả. Số liệu hiển thị cho khách là số server tính, không phải số máy tự tính.

#### Scenario: Khuyến mãi tự động
- **GIVEN** có giảm giá tự động 10% cho danh mục "Áo"
- **WHEN** thu ngân lập giỏ 2 áo giá 200.000 ₫
- **THEN** bản tính có giảm giá 40.000 ₫ với tên khuyến mãi và tổng 360.000 ₫

#### Scenario: Mã giảm giá không dùng được
- **WHEN** thu ngân nhập một mã giảm giá hết hạn
- **THEN** bản tính vẫn trả về tổng không có mã đó, kèm thông báo mã không dùng được

#### Scenario: Thiếu hàng ở kho của máy
- **GIVEN** kho của máy `Q1` còn 1 sản phẩm X, kho online còn 50
- **WHEN** thu ngân lập giỏ 2 sản phẩm X
- **THEN** bản tính báo dòng đó chỉ còn 1 sản phẩm bán được và không cho thanh toán

### Requirement: Đơn tại quầy là đơn hàng của hệ thống
Khi thanh toán, host POS SHALL tạo một đơn hàng cấp cao nhất với kênh bán "Tại quầy", máy, ca, thu ngân, khách và các dòng như bản tính. Đơn dùng địa chỉ kho làm địa chỉ giao và địa chỉ thanh toán, phương thức giao "Tại quầy" phí 0, không gắn cộng tác viên, và hiện trong danh sách đơn của trang quản trị với bộ lọc kênh bán.

#### Scenario: Đơn tiền mặt hiện trong trang quản trị
- **WHEN** thu ngân bán và thu tiền mặt xong một giỏ trên máy `Q1`
- **THEN** trang quản trị có một đơn mới ở trạng thái Hoàn tất, kênh "Tại quầy", máy `Q1`, người tạo là thu ngân
- **AND** đơn đó hiện khi lọc danh sách đơn theo kênh "Tại quầy"

#### Scenario: Khách có liên kết cộng tác viên
- **GIVEN** khách đã chọn từng bấm liên kết của một cộng tác viên đang hoạt động
- **WHEN** thu ngân bán cho khách đó tại quầy
- **THEN** đơn không gắn cộng tác viên và không sinh hoa hồng

### Requirement: Hàng xuất từ kho của máy bán hàng
Đơn tại quầy SHALL chỉ giữ và xuất hàng từ kho của máy bán hàng (kể cả thành phần của combo), không theo thứ tự ưu tiên kho. Đơn đã thanh toán xuất kho ngay, ghi trong sổ kho là bán hàng của đơn đó. Nếu kho của máy không đủ hàng lúc tạo đơn thì đơn không được tạo.

#### Scenario: Xuất kho khi thu tiền
- **GIVEN** kho của máy `Q1` có 10 sản phẩm X
- **WHEN** thu ngân bán 2 sản phẩm X và thu tiền
- **THEN** kho đó còn 8 sản phẩm X, sổ kho có dòng bán 2 của đơn đó
- **AND** tồn của các kho khác không đổi

#### Scenario: Hết hàng ngay lúc thanh toán
- **GIVEN** sản phẩm X vừa được bán hết ở kho của máy sau khi thu ngân tính tiền
- **WHEN** thu ngân bấm thanh toán
- **THEN** hệ thống từ chối với mã `pos-out-of-stock` và số lượng còn lại, không tạo đơn

### Requirement: Gửi lại lệnh bán không tạo đơn trùng
Mỗi lệnh bán SHALL mang một mã do máy sinh. Mã này duy nhất trong máy bán hàng đó. Gửi lại cùng mã thì nhận về đúng đơn đã tạo lần trước, không tạo đơn mới và không trừ kho lần nữa. Dùng lại mã đó với giỏ khác thì bị từ chối.

#### Scenario: Rớt mạng sau khi gửi lệnh bán
- **GIVEN** máy gửi lệnh bán và mất mạng trước khi nhận câu trả lời
- **WHEN** mạng có lại và máy gửi lại đúng lệnh đó
- **THEN** máy nhận về đơn đã tạo lần đầu
- **AND** hệ thống chỉ có một đơn và kho chỉ bị trừ một lần

#### Scenario: Cùng mã với giỏ khác
- **WHEN** máy gửi một lệnh bán dùng lại mã của một đơn đã tạo nhưng các dòng khác đi
- **THEN** hệ thống từ chối với mã `pos-sale-id-conflict`

### Requirement: Khách lẻ và khách có tài khoản
Đơn tại quầy SHALL mặc định thuộc "Khách lẻ": một tài khoản hệ thống không tích điểm, không nhận email và không đăng nhập được. Thu ngân tìm được khách theo số điện thoại, email hoặc tên, và tạo nhanh khách mới bằng họ tên và số điện thoại (email tuỳ chọn). Đơn của khách có tài khoản được tích điểm thưởng như đơn online.

#### Scenario: Bán cho khách lẻ
- **WHEN** thu ngân bán mà không chọn khách
- **THEN** đơn thuộc "Khách lẻ", không ai nhận email xác nhận và không có điểm thưởng nào được cộng

#### Scenario: Tìm khách theo số điện thoại
- **WHEN** thu ngân nhập `0901234567`
- **THEN** hệ thống trả về các khách hàng có số điện thoại đó, không gồm khách vãng lai, nhân viên, người bán hay người giao hàng

#### Scenario: Tạo nhanh khách không có email
- **WHEN** thu ngân tạo khách "Nguyễn Văn B", số `0907654321`, không có email
- **THEN** khách mới được tạo, đơn hiện tại thuộc khách đó
- **AND** không có email nào được gửi tới khách này

#### Scenario: Tích điểm tại quầy
- **GIVEN** chương trình điểm thưởng đang bật và thưởng khi đơn Hoàn tất
- **WHEN** thu ngân bán cho khách đã có tài khoản và thu tiền
- **THEN** khách được cộng điểm của đơn đó

### Requirement: Dữ liệu hoá đơn
Khi đơn được thanh toán, host POS SHALL trả về dữ liệu hoá đơn: tên, địa chỉ, điện thoại cửa hàng và mã số thuế, dòng đầu và dòng cuối hoá đơn trong cài đặt POS, số đơn, giờ theo múi giờ cửa hàng, máy, thu ngân, khách, các dòng, giảm giá, thuế, tổng, phương thức thanh toán, tiền khách đưa và tiền thối. Máy in lại được hoá đơn của một đơn trong ca.

#### Scenario: In lại hoá đơn
- **WHEN** thu ngân chọn "In lại" một đơn đã bán trong ca
- **THEN** máy nhận lại dữ liệu hoá đơn của đơn đó, có ghi "Bản in lại"
