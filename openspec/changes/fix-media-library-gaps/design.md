# Design

## Context

- Các theme Razor dùng Tailwind 4 **không có preflight**. Thứ tự lớp CSS trong mỗi `Styles/site.css`: `vendor < theme < base < components < utilities`. Lớp sau thắng lớp trước, bất kể độ cụ thể của selector. `theme-kit/storefront.css` chỉ gồm các `@import` (đầu tiên là `wwwroot/site.css` của Core.FrontStoreWeb) và được import vào `vendor`. `theme-kit/reboot.css` nằm ở `base`.
- Hiện ảnh trong nội dung chỉ co theo khung khi khối bao ngoài có lớp prose (`gs-prose`, `fs-prose`, `vb-prose`) hoặc biến `@rich` của view tin tức. Ba chỗ in HTML không có lớp nào như vậy:
  - `Cms.FrontStoreWeb/.../Page/PageDetail.cshtml`: GreenStore và FashionStore không có view riêng nên dùng view này.
  - `Core.FrontStoreWeb/.../WidgetZone/Default.cshtml` và `_WidgetInstances.cshtml`: in thẳng HtmlWidget.
  - `Orders.FrontStoreWeb/.../Affiliate/Index.cshtml`: khung điều khoản cộng tác viên.
- Next.js có preflight và `.rich-text img`, nên không bị lỗi này.
- `Lightbox` (BackOfficeWeb) hiện nhận `items` + `index`. `MediaBrowser` lưu `preview` là vị trí trong trang hiện tại. Sự kiện kéo thả trong portal của dialog được React chuyển ngược lên `onDrop` của `MediaBrowser`, nên thả file vào lightbox sẽ tải ảnh lên, về trang 1, và danh sách đổi trong khi lightbox vẫn mở.

## Goals / Non-Goals

**Goals:**
- Một quy tắc mặc định duy nhất để ảnh không bao giờ rộng hơn khung chứa trên storefront Razor, không phải nhớ thêm lớp bao ở từng view.
- Lightbox hiện đúng ảnh đã bấm, dù danh sách phía sau có đổi thế nào.

**Non-Goals:**
- Không đổi kiểu chữ hay khoảng cách của nội dung (prose).
- Không đụng Next.js, Store API, server.

## Decisions

### 1. Rule `img` toàn cục ở đầu `site.css` của Core.FrontStoreWeb (lớp `vendor`)

```css
img { max-width: 100%; height: auto; }
```

Rule đặt ở dòng đầu của `src/FrontStoreWeb/Modules/VibeCommerce.Module.Core.FrontStoreWeb/wwwroot/site.css`, nên đi vào lớp `vendor` trước mọi CSS khác.

- **Vì sao không đặt ở `reboot.css` (lớp `base`)**: `base` đứng sau `vendor`, nên `height: auto` ở đó sẽ đè mọi quy tắc ảnh trong `vendor` dù cụ thể hơn, ví dụ `#carousel img { height: 120px }` trong `product-detail.css` (rule này hiện không còn dùng, nhưng cho thấy rủi ro).
- **Vì sao không đặt ở `theme-kit/storefront.css`**: file đó chỉ có `@import`, mà CSS không cho đặt rule trước `@import`. Đặt sau các `@import` thì vẫn được, nhưng đầu file nền chung là chỗ tự nhiên của một rule mặc định.
- **Trong cùng lớp `vendor`**, selector `img` có độ cụ thể thấp nhất, nên các rule có class/id như `.cart-list .product-image img`, `.leaflet-container img` vẫn thắng. Các lớp `theme`, `components`, `utilities` đứng sau nên luôn thắng (ví dụ ảnh SpaceBar của Vibe có `width="44" height="44"` kèm `tw:size-11`).
- **Đã cân nhắc**: thêm lớp bao vào từng view (3 view gốc + điều khoản cộng tác viên). Bỏ vì chỗ in HTML mới sau này sẽ lại quên. Lỗi này lọt chính vì cách làm đó.

### 2. Vẫn chỉ lưu `width` của ảnh trong nội dung

Giữ `ContentImage` như hiện tại (không ghi `height`). Lưu `height` thì giữ được chỗ cho ảnh, tránh trang giật khi ảnh tải. Nhưng HTML còn được Store API trả cho client headless: client nào có CSS `max-width: 100%` mà thiếu `height: auto` thì ảnh sẽ bị méo. Ảnh trong mô tả thường nằm dưới màn hình đầu tiên, nên cái được nhỏ hơn cái mất. Không template email nào nhúng HTML từ editor. Vì vậy cũng **không lưu kích thước ảnh ở server**.

### 3. `Lightbox` chỉ một ảnh, `MediaBrowser` giữ `MediaItem`

- API mới: `Lightbox({ image: LightboxItem | null, onClose, actions?: (image) => ReactNode })`. Còn: ảnh co vừa màn hình, khung chờ khi đang tải, kích thước thật (px) đọc lúc ảnh tải xong, phóng to 100% (`Toggle` hoặc bấm vào ảnh), "Mở ảnh gốc". Bỏ: điều hướng, phím, vuốt, dải ảnh nhỏ, tải trước ảnh kế bên.
- Trong lúc dialog chạy hiệu ứng đóng, component vẫn giữ ảnh cuối cùng (giống cách hiện tại), để không lộ khung trống.
- `MediaBrowser` lưu `preview: MediaItem | null`, tức chính ảnh được bấm, không lưu vị trí. Các nút trong lightbox thao tác trên ảnh đó. Trạng thái đã chọn vẫn tính từ `selectedIds` theo `item.id`, nên luôn đúng.
- **Đã cân nhắc**: lưu `previewId` rồi tìm lại trong `items` (đóng lightbox khi ảnh không còn trong trang). Bỏ vì khi chỉ xem một ảnh thì giữ bản chụp của ảnh là đủ và đơn giản hơn. Ảnh có bị xoá ở chỗ khác thì người dùng chỉ thấy ảnh lỗi khi tải, không thấy nhầm ảnh.

## Risks / Trade-offs

- **[Rủi ro] Ảnh nào đang cố ý rộng hơn khung cha sẽ bị co** (ví dụ ảnh trong vùng trượt ngang). → Mình đã rà các thẻ `<img>` và quy tắc ảnh trong `vendor`/`components`, chưa thấy chỗ nào. Kiểm tra trên trình duyệt trang chủ, danh mục, sản phẩm, giỏ hàng, bản đồ vận đơn (Leaflet) ở cả 3 theme.
- **[Phát hiện khi làm] Ảnh cỡ cố định trong ô bảng bị bóp**: ảnh có `max-width` theo phần trăm trong ô bảng tự giãn thì chiều rộng tối thiểu của nó tính về 0, nên ô bảng bóp ảnh lại. Ảnh giỏ hàng (`.cart-list .product-image img`, rộng 120px) từng bị bóp còn 0px ở 390px. → Rule đó thêm `max-width: none`. Không miễn trừ mọi `td img`, vì ảnh trong bảng của nội dung nên co (đo ở 390px: 148px thay vì tràn trang tới 550px). Các ảnh khác trong ô bảng (portal người bán, lịch sử đơn, trả hàng, mã QR) đo lại không đổi.
- **[Rủi ro] Leaflet**: ô bản đồ là `<img>`. → `leaflet.css` đặt `max-width: none !important` cho ô bản đồ và marker. `!important` ở lớp thấp hơn vẫn thắng khai báo thường ở lớp cao hơn, và kích thước ô được đặt bằng inline style, nên không bị ảnh hưởng. Vẫn mở bản đồ vận đơn ra kiểm tra.
- **[Đánh đổi] Bỏ code điều hướng khỏi `Lightbox`** thì sau này cần xem cả bộ ảnh phải làm lại. → Khôi phục được từ git.
- **[Phát hiện khi làm] Một lần thả qua dialog đến `onDrop` hai lần**: React nghe sự kiện ở cả `div` portal của dialog lẫn `body` (một portal khác gắn vào `body`), nên thả tệp vào lightbox từng tải lên hai lần. → `MediaBrowser` bỏ qua tệp thả vào dialog mở từ nó (`event.target` không nằm trong vùng của nó), vẫn `preventDefault` để trình duyệt không mở tệp, và đánh dấu sự kiện gốc đã xử lý (`WeakSet`) để một lần thả chỉ tải một lần (hộp chọn ảnh của trình soạn thảo cũng nằm trong dialog).
- **[Phát hiện khi làm] Bảng giỏ hàng tràn ngang trên điện thoại** (có từ trước: 5 cột + ảnh 120px không vừa 390px). → Dưới `md`, mỗi dòng thành lưới `5rem | 1fr | auto` bằng utility `max-md:` trong view của module (GreenStore, FashionStore; Vibe có view riêng). Viền trên của dòng dùng `[border-top:1px_solid_…]`, vì không có preflight thì `border-solid` làm hiện viền 3px ở cả bốn cạnh.

## Migration Plan

Chỉ đổi frontend và CSS: build lại CSS 3 theme (`cd src/FrontStoreWeb && npm run build`, output được commit) và build lại BackOfficeWeb. Không có bước dữ liệu. Muốn quay lại thì revert commit.
