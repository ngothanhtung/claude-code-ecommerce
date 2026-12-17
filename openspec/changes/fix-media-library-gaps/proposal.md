# Proposal

## Why

Thư viện ảnh của RichTextEditor vừa làm còn ba chỗ hở. Ảnh trong nội dung tràn màn hình điện thoại ở những chỗ storefront in HTML mà không có CSS co ảnh. Lightbox của BackOfficeWeb có thể hiện nhầm ảnh khi danh sách đổi trong lúc đang mở. Và lightbox mang theo phần xem cả bộ ảnh (trước/sau, dải ảnh nhỏ) mà không chỗ nào dùng. Nên sửa ngay vì editor giờ cho kéo ảnh tới `width` lớn và form HtmlWidget dùng chính editor này, nên lỗi tràn dễ gặp hơn trước.

## What Changes

- Storefront (FrontStoreWeb, 3 theme): mọi ảnh mặc định co theo khung chứa (`max-width: 100%; height: auto`) nhờ một rule toàn cục nằm đầu lớp CSS `vendor`. Sửa được thân trang CMS ở GreenStore/FashionStore (view gốc của module không có lớp prose), HtmlWidget ở hai view gốc của Core, khung điều khoản cộng tác viên, và mọi chỗ in HTML thêm sau này.
- BackOfficeWeb: lightbox chỉ xem **đúng ảnh vừa bấm**. Lúc bấm, nó giữ chính ảnh đó (`MediaItem`) chứ không giữ vị trí trong trang, nên danh sách có đổi phía sau cũng không hiện nhầm ảnh.
- BackOfficeWeb: rút gọn component `Lightbox` về một ảnh: bỏ trước/sau, phím ← → Home End, vuốt, dải ảnh nhỏ, tải trước ảnh kế bên. Giữ ảnh co vừa màn hình, phóng to 100%, mở ảnh gốc và chỗ gắn nút thao tác (sao chép, chọn/bỏ chọn, sửa, xoá). **BREAKING** (chỉ trong mã admin): API của `Lightbox` đổi từ `items`/`index`/`onIndexChange` sang `image`/`onClose`.
- Storefront (GreenStore, FashionStore): trang giỏ hàng vừa màn hình điện thoại. Dưới mốc `md` mỗi dòng của bảng giỏ hàng thành một lưới (ảnh 80px | tên, giá, số lượng | nút xoá), thay cho bảng 5 cột tràn ngang. Từ `md` trở lên giữ nguyên bảng.
- BackOfficeWeb: thả tệp vào hộp thoại mở từ thư viện (lightbox) không tải gì lên, trình duyệt cũng không tự mở tệp; một lần thả chỉ tải lên một lần (trước đây thả qua dialog bị tải hai lần).
- Giữ nguyên quy tắc editor chỉ lưu `width` của ảnh, không lưu `height`, và không lưu kích thước ảnh ở server.

Ngoài phạm vi:
- Quét và nhập ảnh editor tải lên trước khi có thư viện: dự án đang dev, dữ liệu mẫu không có ảnh trong nội dung.
- Lightbox tự sang trang sau, xem cả bộ ảnh.
- Lớp prose (khoảng cách heading, danh sách, bảng) cho thân trang CMS ở GreenStore/FashionStore: chuyện trình bày, làm sau.

## Capabilities

### New Capabilities
- `media-library`: thư viện ảnh nội dung của trang quản trị, gồm cách ảnh chèn qua editor hiển thị trên storefront (co theo khung, chỉ lưu `width`) và cách xem một ảnh của thư viện (lightbox).

### Modified Capabilities
<!-- Chưa có spec nào trong openspec/specs/. -->

## Impact

- `src/FrontStoreWeb/Modules/VibeCommerce.Module.Core.FrontStoreWeb/wwwroot/site.css` (thêm một rule ở đầu file; các theme import nó vào lớp `vendor` qua `theme-kit/storefront.css`), CSS đã build của 3 theme (`wwwroot/site.css`, output được commit).
- `src/FrontStoreWeb/Modules/VibeCommerce.Module.ShoppingCart.FrontStoreWeb/Areas/ShoppingCart/Views/Cart/Index.cshtml` (lưới trên điện thoại).
- `src/BackOfficeWeb/src/components/lightbox.tsx`, `components/media-library.tsx`, `pages/media.tsx`, `locales/en.json`.
- `CLAUDE.md` (đoạn "Image library").
- Không đổi server, API, database hay migration. Next.js không đổi (Tailwind preflight đã co ảnh).
