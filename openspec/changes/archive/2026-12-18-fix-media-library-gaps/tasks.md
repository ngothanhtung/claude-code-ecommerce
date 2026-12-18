# Tasks

## 1. Ảnh trong nội dung co theo khung trên storefront

- [x] 1.1 Thêm `img { max-width: 100%; height: auto; }` vào dòng đầu `src/FrontStoreWeb/Modules/VibeCommerce.Module.Core.FrontStoreWeb/wwwroot/site.css`, kèm một dòng chú thích lý do (lớp `vendor`, thay cho preflight). Kiểm tra: rule nằm trước mọi rule khác của file.
- [x] 1.2 Build lại CSS các theme (`cd src/FrontStoreWeb && npm run build`). Kiểm tra: trong `wwwroot/site.css` của GreenStore, FashionStore và Vibe, rule `img{max-width:100%;height:auto}` nằm trong `@layer vendor`; `git diff` chỉ đổi ở 3 file CSS này và file nguồn.
- [x] 1.3 Xoá rule chết `#carousel img` khỏi `Catalog.FrontStoreWeb/wwwroot/product-detail.css` nếu `grep` vẫn xác nhận không view/script nào dùng `#carousel`, rồi build lại như 1.2. Kiểm tra: `grep -rn carousel` trong view/script không còn tham chiếu nào tới id này.
- [x] 1.4 Kiểm tra trên trình duyệt ở cỡ 390px và 1280px, cho cả 3 theme: một trang CMS có ảnh `width="1200"` (GreenStore/FashionStore dùng view gốc), một HtmlWidget có ảnh rộng, khung điều khoản ở `/user/affiliate`. Kiểm tra: ảnh co vừa khung, không méo, trang không có thanh cuộn ngang.
- [x] 1.5 Kiểm tra không vỡ ảnh có kích thước do theme đặt: biểu tượng SpaceBar của Vibe (44px), ảnh trong giỏ hàng và lịch sử đơn, gallery và lightbox trang sản phẩm, bản đồ vận đơn (ô và marker Leaflet), ảnh sản phẩm ở trang danh mục. Kiểm tra: hiển thị giống trước khi sửa.
- [x] 1.6 Cập nhật CLAUDE.md (phần Themes, đoạn "No preflight"): ảnh mặc định `max-width: 100%; height: auto` từ đầu `site.css` của Core.FrontStoreWeb (lớp `vendor`); quy tắc ảnh riêng đặt ở `components`/`utilities` hoặc selector cụ thể hơn trong `vendor`. Kiểm tra: đoạn văn khớp với code.
- [x] 1.7 Giỏ hàng (view của module, GreenStore/FashionStore) dưới `md`: mỗi dòng thành lưới ảnh 80px | tên, giá, số lượng | nút xoá; build lại CSS theme. Kiểm tra: ở 360/390/768px dòng là lưới và bảng vừa cột, từ 900px vẫn là bảng với ảnh 120px; trang giỏ không cuộn ngang.

## 2. Lightbox chỉ xem một ảnh

- [x] 2.1 Viết lại `src/BackOfficeWeb/src/components/lightbox.tsx` theo API `Lightbox({ image, onClose, actions })`. Giữ: ảnh co vừa màn hình, khung chờ khi tải, kích thước thật, phóng to 100% (nút hoặc bấm ảnh), "Mở ảnh gốc", giữ ảnh cuối khi đang đóng. Bỏ: trước/sau, phím, vuốt, dải ảnh nhỏ, tải trước. Kiểm tra: `npx tsc -b` báo lỗi ở các chỗ còn dùng API cũ (sửa ở 2.2, 2.3).
- [x] 2.2 Trong `components/media-library.tsx`, đổi `preview` sang `MediaItem | null` (giữ chính ảnh được bấm), truyền `image`/`onClose`, và để `actions` nhận ảnh đó: sao chép; chọn/bỏ chọn ở chế độ chọn (trạng thái tính từ `selectedIds`); sửa và xoá (đóng lightbox trước) khi có `onEdit`/`onDelete`. Kiểm tra: `npx tsc -b` sạch cho file này.
- [x] 2.3 Trong `pages/media.tsx` (dialog sửa ảnh), dùng API mới: `image` là ảnh đang sửa hoặc `null`. Kiểm tra: `npx tsc -b` sạch.
- [x] 2.4 Bỏ các chuỗi không còn dùng khỏi `src/BackOfficeWeb/src/locales/en.json` ("Ảnh trước", "Ảnh sau", "Danh sách ảnh"…), bổ sung chuỗi mới nếu có. Kiểm tra: script so `t("…")` của 3 file với `en.json` không còn thiếu, và `grep` không thấy chuỗi đã bỏ trong `src/`.
- [x] 2.5 Chạy `npx tsc -b`, `npm run lint`, `npm run build` trong `src/BackOfficeWeb`. Kiểm tra: không lỗi, không có cảnh báo lint mới ở các file đã sửa.
- [x] 2.6 Kiểm tra trên trình duyệt theo các kịch bản "Xem một ảnh của thư viện" và "Công cụ trong hộp thoại xem ảnh" của spec: bấm ảnh và nút "Xem ảnh" trên `/media`; "Xem ảnh" trong hộp thoại chọn ảnh của editor (bấm ảnh nhỏ vẫn là chọn); thả một file vào lightbox thì ảnh đang xem không đổi; phím mũi tên không đổi ảnh; tài khoản không có `media.manage` thì không thấy nút sửa/xoá. Kiểm tra: mọi kịch bản đúng như spec.
- [x] 2.7 Kiểm tra kịch bản "Ảnh chèn qua trình soạn thảo chỉ lưu chiều rộng": kéo góc ảnh rồi lưu; chèn ảnh không đổi cỡ rồi lưu; mở HTML có sẵn `height` rồi lưu lại. Kiểm tra: HTML lưu chỉ có `width` (hoặc không có cả hai) như spec. Không cần sửa code nếu `ContentImage` đã đúng.
- [x] 2.8 Cập nhật CLAUDE.md (đoạn "Image library"): `Lightbox` chỉ xem một ảnh (`image`, `onClose`, `actions`, phóng to 100%, mở ảnh gốc), bỏ câu "previous/next… thumbnail strip; reuse it for any image gallery". Kiểm tra: đoạn văn khớp với code.
- [x] 2.9 `MediaBrowser`: thả tệp vào dialog mở từ nó (lightbox) không tải lên nhưng vẫn `preventDefault`; mỗi sự kiện thả gốc chỉ xử lý một lần. Kiểm tra: thả vào lưới `/media` và lưới hộp chọn ảnh tải đúng 1 ảnh, thả vào lightbox tải 0 ảnh; `tsc`, lint sạch.

## Workflow follow-up

- Sau khi review xong: archive change bằng `openspec archive fix-media-library-gaps` để tạo spec `media-library` trong `openspec/specs/`.
