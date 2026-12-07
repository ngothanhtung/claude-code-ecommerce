#!/usr/bin/env python3
"""
Generates the "FashionStore" sample data set (Vietnamese clothing store) for the SampleData module.

Output: src/Core/Modules/VibeCommerce.Module.SampleData/SampleContent/FashionStore/
  ResetToSampleData_Postgres.sql   one statement per line (PostgreSQL is the only supported database)
  CREDITS.md                       Unsplash attribution
  Images/                          copied from ./images (Unsplash License photos)

Run: python3 src/FrontStoreWeb/Themes/VibeCommerce.Theme.FashionStore/sample-data/build_sample_data.py

Notes
- Shares its SQL emitter with src/FrontStoreWeb/theme-src/GreenStore/sample-data/build_sample_data.py (copied, so each
  set can be regenerated on its own).
- Clothes and shoes have a "Size" option (seeded ProductOption Id 2). Each size is a child product
  (IsVisibleIndividually = false, NormalizedName = size) linked to its parent with LinkType 1 (Super),
  the same structure the upstream Fashion sample uses.
- SqlRepository runs every statement through EF Core ExecuteSqlRaw, which treats { } as format
  placeholders. Literal braces (widget and option JSON) are therefore doubled.
- Prices are in VND; the script also switches the store currency to vi-VN with 0 decimals.
"""
import json
import shutil
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.dont_write_bytecode = True  # no __pycache__ in the repo
sys.path.insert(0, str(HERE.parents[1] / "theme-kit"))
import sample_inventory as inv  # noqa: E402  (shared with the other sets: warehouses, documents, counts, ledger)

REPO = HERE.parents[4]
OUT = REPO / "src/Core/Modules/VibeCommerce.Module.SampleData/SampleContent/FashionStore"
IMAGES_SRC = HERE / "images"
CREDITS = json.loads((HERE / "unsplash-credits.json").read_text(encoding="utf-8"))

ADMIN_ID = 10          # admin@vibecommerce.com (seeded)
TAX_CLASS_ID = 1       # Standard VAT (seeded)
SIZE_OPTION_ID = 2     # ProductOption "Size" (seeded)
TS = "2025-01-01T08:00:00+07:00"  # must be in the past: widgets use it as PublishStart

# ---------------------------------------------------------------------------
# Data
# ---------------------------------------------------------------------------
CATEGORIES = [
    # id, name, slug, parent, display order (CategoryMenuViewComponent sorts DESCENDING: higher shows first)
    (1, "Nữ", "thoi-trang-nu", None, 4),
    (2, "Nam", "thoi-trang-nam", None, 3),
    (3, "Giày dép", "giay-dep", None, 2),
    (4, "Túi và phụ kiện", "tui-phu-kien", None, 1),
    (5, "Váy đầm", "vay-dam", 1, 2),
    (6, "Áo nữ", "ao-nu", 1, 1),
    (7, "Chân váy", "chan-vay", 1, 0),
    (8, "Áo nam", "ao-nam", 2, 1),
    (9, "Quần nam", "quan-nam", 2, 0),
]

# Category thumbnails: a copy of one product photo per category, saved as fashionstore-category-<slug>.jpg with its own
# media row (the back office renames a category's media row when its image is replaced, and deleting a product image
# deletes the file, so neither may be shared with a product).
CATEGORY_IMAGES = {1: "women-blazer", 2: "denim-jacket", 3: "white-sneakers", 4: "leather-crossbody", 5: "floral-dress", 6: "white-blouse", 7: "pleated-skirt", 8: "polo-shirt", 9: "chinos"}


def category_image_files():
    """Category id -> (thumbnail file name, source photo in ./images)."""
    return {cid: (f"fashionstore-category-{slug}.jpg", f"fashionstore-{CATEGORY_IMAGES[cid]}.jpg") for cid, _name, slug, *_ in CATEGORIES}


def copied_image_files():
    """(file name, source photo) of every image that is a copy of another one: category thumbnails and combo photos."""
    return list(category_image_files().values()) + [c[3] for c in COMBOS]

BRANDS = [
    (1, "Lụa Bảo Lộc", "lua-bao-loc"),
    (2, "Chàm Studio", "cham-studio"),
    (3, "Xưởng Denim Sài Gòn", "xuong-denim-sai-gon"),
    (4, "Da Thuộc Hội An", "da-thuoc-hoi-an"),
    (5, "Mây Tre Phú Vinh", "may-tre-phu-vinh"),
]

CLOTHES = ["S", "M", "L", "XL"]
SHOES = ["37", "38", "39", "40", "41"]

# id, name, slug, image key, categories, brand, price, old price, featured, sizes, material, care, short, description
PRODUCTS = [
    (1, "Váy lụa hai dây màu be", "vay-lua-hai-day-mau-be", "silk-slip-dress", [1, 5], 1, 1290000, None, True, CLOTHES,
     "100% lụa tơ tằm Bảo Lộc", "Giặt tay nước lạnh, phơi trong bóng râm",
     "Lụa tơ tằm mềm rủ, mát khi mặc ngày nóng.", "Váy hai dây cắt xéo vải nên ôm nhẹ theo dáng mà không bó. Dây vai điều chỉnh được. Mặc riêng hoặc khoác thêm blazer khi đi làm."),
    (2, "Đầm linen suông không tay", "dam-linen-suong-khong-tay", "linen-dress", [1, 5], 2, 990000, 1190000, True, CLOTHES,
     "100% linen", "Giặt máy chế độ nhẹ, ủi khi vải còn ẩm",
     "Linen thoáng, dáng suông dễ mặc cả ngày.", "Đầm linen dáng suông dài qua gối, có túi hai bên. Linen càng giặt càng mềm, nếp nhăn nhẹ là đặc trưng của vải."),
    (3, "Đầm hoa nhí đỏ", "dam-hoa-nhi-do", "floral-dress", [1, 5], 2, 850000, None, False, CLOTHES,
     "Lụa satin pha", "Giặt tay, không vắt mạnh",
     "Hoa nhí trên nền đỏ, dáng midi nữ tính.", "Đầm hoa nhí cổ tim, dây mảnh, dài ngang bắp chân. Hợp đi biển, dạo phố hoặc hẹn hò cuối tuần."),
    (4, "Áo dài lụa trắng", "ao-dai-lua-trang", "ao-dai", [1, 5], 1, 1890000, None, True, CLOTHES,
     "Lụa tơ tằm Bảo Lộc, lót cotton", "Giặt khô hoặc giặt tay nhẹ",
     "Áo dài lụa trắng, may đo theo bảng size chuẩn.", "Áo dài tà dài, cổ cao 3 phân, tay ráp lăng. Vải lụa trắng ngà không xuyên thấu nhờ lớp lót cotton mỏng. Có thể đặt sửa số đo sau khi nhận."),
    (5, "Áo blouse trắng tay bồng", "ao-blouse-trang-tay-bong", "white-blouse", [1, 6], 2, 690000, None, False, CLOTHES,
     "Cotton voan", "Giặt máy chế độ nhẹ trong túi lưới",
     "Tay bồng, bo chun nhẹ ở gấu áo.", "Áo blouse cotton voan trắng, tay bồng nhún, gấu bo chun. Sơ vin với chân váy hoặc quần jeans đều hợp."),
    (6, "Áo len dệt kim nâu đất", "ao-len-det-kim-nau-dat", "knit-sweater", [1, 6], 2, 750000, 890000, False, CLOTHES,
     "70% cotton, 30% len merino", "Giặt tay, phơi nằm ngang để giữ dáng",
     "Len dệt kim dày vừa, ấm mà không bí.", "Áo len cổ tròn màu nâu đất, dệt kim dày vừa, dáng hơi rộng. Mặc riêng hoặc khoác ngoài sơ mi khi trời se lạnh."),
    (7, "Áo blazer kẻ caro xám", "ao-blazer-ke-caro-xam", "women-blazer", [1, 6], 2, 1450000, None, True, CLOTHES,
     "Vải tuýt pha len, lót lụa", "Giặt khô",
     "Blazer dáng suông, đệm vai mỏng.", "Blazer kẻ caro xám hai hàng khuy, đệm vai mỏng, lót lụa bên trong. Mặc đi làm với quần âu hoặc phối cùng jeans cho cuối tuần."),
    (8, "Chân váy xếp ly trắng", "chan-vay-xep-ly-trang", "pleated-skirt", [1, 7], 2, 620000, None, False, CLOTHES,
     "Polyester chống nhăn", "Giặt máy, treo lên ngay sau khi giặt",
     "Ly ép nhiệt giữ nếp sau nhiều lần giặt.", "Chân váy xếp ly dài qua bắp chân, cạp chun sau lưng nên dễ mặc. Ly ép nhiệt không bị mất nếp khi giặt máy."),
    (9, "Áo sơ mi linen cổ tàu", "ao-so-mi-linen-co-tau", "linen-shirt", [2, 8], 2, 720000, None, True, CLOTHES,
     "100% linen", "Giặt máy chế độ nhẹ, ủi khi còn ẩm",
     "Cổ tàu, tay ngắn, vải linen trắng mộc.", "Sơ mi linen cổ tàu, nẹp khuy ngắn, tay ngắn. Dáng thẳng, mặc thả ngoài quần short hay quần kaki đều gọn."),
    (10, "Áo thun cotton hữu cơ trắng", "ao-thun-cotton-huu-co-trang", "white-tshirt", [2, 8], 2, 320000, 390000, False, CLOTHES,
     "100% cotton hữu cơ, 220 gsm", "Giặt máy nước lạnh, lộn trái khi phơi",
     "Vải dày 220 gsm, cổ không bai sau khi giặt.", "Áo thun cổ tròn trắng trơn, cotton hữu cơ dệt dày, đường may cổ hai lớp nên không bai dão."),
    (11, "Áo polo cotton piqué", "ao-polo-cotton-pique", "polo-shirt", [2, 8], 2, 450000, None, False, CLOTHES,
     "100% cotton piqué", "Giặt máy, không sấy nóng",
     "Năm màu cơ bản, dệt piqué thoáng khí.", "Áo polo cotton piqué, cổ dệt bo, xẻ tà hai bên. Có màu đen, trắng, xám, hồng và be."),
    (12, "Áo khoác denim cổ nhung", "ao-khoac-denim-co-nhung", "denim-jacket", [2, 8], 3, 1150000, None, True, CLOTHES,
     "Denim 13 oz, cổ nhung tăm", "Giặt lộn trái, lần đầu giặt riêng",
     "Denim raw 13 oz, cổ nhung tăm màu bò.", "Áo khoác denim nhuộm chàm đậm, cổ nhung tăm, khuy đồng. Vải sẽ bạc màu dần theo cách bạn mặc."),
    (13, "Quần jeans ống đứng", "quan-jeans-ong-dung", "jeans", [2, 9], 3, 890000, None, True, CLOTHES,
     "Denim cotton 12 oz", "Giặt lộn trái, nước lạnh",
     "Ống đứng, cạp vừa, gấu lơ-vê sẵn.", "Quần jeans ống đứng xanh trung bình, cạp vừa, năm túi. Gấu có thể cắt ngắn miễn phí tại cửa hàng."),
    (14, "Quần kaki dáng côn", "quan-kaki-dang-con", "chinos", [2, 9], 2, 650000, None, False, CLOTHES,
     "98% cotton, 2% spandex", "Giặt máy, ủi mặt trái",
     "Co giãn nhẹ, ống côn gọn gàng.", "Quần kaki màu be, dáng côn, co giãn nhẹ nên ngồi lâu vẫn thoải mái. Mặc đi làm hay đi chơi đều hợp."),
    (15, "Quần short linen", "quan-short-linen", "linen-shorts", [2, 9], 2, 420000, None, False, CLOTHES,
     "Linen pha cotton", "Giặt máy chế độ nhẹ",
     "Cạp chun có dây rút, dài trên gối.", "Quần short linen màu rêu nhạt, cạp chun dây rút, hai túi chéo. Hợp đi biển và ngày hè."),
    (16, "Giày sneaker da trắng", "giay-sneaker-da-trang", "white-sneakers", [3], 4, 1350000, None, True, SHOES,
     "Da bò nappa, đế cao su", "Lau bằng khăn ẩm, không giặt máy",
     "Da bò mềm, đế cao su khâu viền.", "Sneaker da trắng tối giản, lót da, đế cao su khâu viền chắc chắn. Mang được với cả váy và quần."),
    (17, "Giày lười da bò nâu", "giay-luoi-da-bo-nau", "loafers", [3], 4, 1650000, 1890000, False, SHOES,
     "Da bò thuộc thực vật", "Đánh xi định kỳ, cất trong túi vải",
     "Penny loafer da nâu, may tay tại Hội An.", "Giày lười kiểu penny loafer, da bò thuộc thực vật, may tay tại xưởng Hội An. Da sẽ lên màu đẹp hơn theo thời gian."),
    (18, "Sandal đế xuồng quai chéo", "sandal-de-xuong-quai-cheo", "sandals", [3], 4, 590000, 690000, False, SHOES,
     "Da tổng hợp, đế gỗ ép", "Lau bằng khăn khô",
     "Đế xuồng 6 phân, quai chéo màu mận.", "Sandal đế xuồng cao 6 phân, quai chéo màu mận chín, có khoá cài sau gót. Cao mà vẫn êm khi đi lâu."),
    (19, "Giày cao gót mũi nhọn kem", "giay-cao-got-mui-nhon-kem", "high-heels", [3], 4, 1190000, None, False, SHOES,
     "Da lộn, gót 8 phân", "Chải bằng bàn chải da lộn",
     "Gót 8 phân, mũi nhọn thanh lịch.", "Giày cao gót mũi nhọn màu kem, da lộn mềm, gót 8 phân có lớp đệm êm ở mũi chân."),
    (20, "Túi tote vải canvas", "tui-tote-vai-canvas", "canvas-tote", [4], 5, 390000, None, False, None,
     "Canvas cotton 12 oz", "Giặt tay",
     "Đựng vừa laptop 14 inch.", "Túi tote canvas mộc, quai dài đeo vai, đáy rộng 10 phân. Đựng vừa laptop 14 inch và đồ dùng hằng ngày."),
    (21, "Túi da đeo chéo nâu bò", "tui-da-deo-cheo-nau-bo", "leather-crossbody", [4], 4, 1890000, None, True, None,
     "Da bò nguyên tấm", "Lau bằng khăn mềm, tránh nước",
     "Da bò nguyên tấm, quai đeo chỉnh được.", "Túi đeo chéo nắp gập, da bò nguyên tấm màu nâu bò, khoá nam châm. Có ngăn nhỏ bên trong đựng thẻ."),
    (22, "Nón cói rộng vành", "non-coi-rong-vanh", "straw-hat", [4], 5, 290000, None, False, None,
     "Cói tự nhiên đan tay", "Để nơi khô ráo, tránh gấp vành",
     "Cói đan tay tại làng nghề Phú Vinh.", "Nón cói rộng vành 9 phân, đan tay tại làng nghề Phú Vinh. Che nắng tốt khi đi biển hay dạo phố."),
    (23, "Khăn lụa vuông họa tiết hoa", "khan-lua-vuong-hoa-tiet-hoa", "silk-scarf", [4], 1, 450000, None, False, None,
     "100% lụa tơ tằm, 90 x 90 cm", "Giặt tay nước lạnh",
     "Khăn vuông 90 cm, in hoạ tiết hoa.", "Khăn lụa vuông in hoa, viền cuốn tay. Quàng cổ, buộc tóc hoặc thắt vào quai túi đều đẹp."),
    (24, "Thắt lưng da bò đan", "that-lung-da-bo-dan", "leather-belt", [4], 4, 550000, None, False, None,
     "Da bò đan tay, khoá thép không gỉ", "Lau bằng khăn mềm",
     "Đan tay, đục lỗ ở mọi vị trí.", "Thắt lưng da bò đan tay bản 3 phân, khoá thép không gỉ. Có thể cài ở bất kỳ vị trí nào nên vừa mọi vòng eo."),
]

# Size variants: (parent id, size) -> child product id, in the order build_rows() creates them (from 101).
VARIANTS = {}
for _p in PRODUCTS:
    for _size in _p[9] or []:
        VARIANTS[(_p[0], _size)] = 101 + len(VARIANTS)


def sizes_of(*pids):
    return [VARIANTS[(pid, size)] for pid in pids for size in next(p[9] for p in PRODUCTS if p[0] == pid)]


# Combos (Module.Inventory ProductComponent): no stock of their own, sold from their components' stock (simple
# products or one size of a product, never a parent with sizes).
# id, name, slug, image file (own copy of a photo: deleting a product image deletes its file), categories, price, short, description, parts
COMBOS = [
    (25, "Set công sở blazer và chân váy (size M)", "set-cong-so-blazer-chan-vay-size-m", ("fashionstore-combo-set-cong-so.jpg", "fashionstore-women-blazer.jpg"),
     [1], 1890000, "Blazer kẻ caro xám và chân váy xếp ly trắng, size M.",
     "Set phối sẵn cho ngày đi làm: áo blazer kẻ caro xám và chân váy xếp ly trắng, cùng size M. Mua theo set rẻ hơn mua lẻ.",
     [(VARIANTS[(7, "M")], 1), (VARIANTS[(8, "M")], 1)]),
    (26, "Bộ phụ kiện đi biển", "bo-phu-kien-di-bien", ("fashionstore-combo-phu-kien-di-bien.jpg", "fashionstore-straw-hat.jpg"),
     [4], 990000, "Nón cói, túi tote canvas và khăn lụa cho chuyến đi biển.",
     "Nón cói rộng vành, túi tote vải canvas và khăn lụa vuông họa tiết hoa trong một hộp quà.",
     [(22, 1), (20, 1), (23, 1)]),
]

# product id -> (rating, title, comment, reviewer)
REVIEWS = [
    (1, 5, "Lụa rất mát", "Váy mặc mát, lụa mềm, đúng size theo bảng.", "Ngọc Trâm"),
    (4, 5, "Áo dài đẹp", "Đường may kỹ, mặc chụp ảnh Tết rất đẹp.", "Thu Hà"),
    (13, 4, "Jeans vừa vặn", "Chọn size M theo bảng là vừa, vải dày dặn.", "Quốc Bảo"),
]

CAROUSEL = [  # image key, caption, sub caption, link text, target
    ("banner-editorial", "Màu đỏ cho mùa lễ hội", "Bộ sưu tập Thu Đông", "Xem đồ nữ", "/thoi-trang-nu"),
    ("banner-boutique", "Sơ mi và áo thun mới về", "Cotton hữu cơ, linen, piqué", "Xem đồ nam", "/thoi-trang-nam"),
    ("banner-summer", "Phụ kiện cho mọi ngày", "Túi da, khăn lụa, nón cói", "Xem phụ kiện", "/tui-phu-kien"),
]

PRODUCT_WIDGETS = [  # id, name, category id, number, order by
    (2, "Hàng mới về", None, 8, "Newest"),
    (3, "Đang giảm giá", None, 4, "Discount"),
    (4, "Đồ nữ", 1, 4, "Newest"),
    (5, "Đồ nam", 2, 4, "Newest"),
]

PAGES = [  # id, name, slug, body
    (1, "Trung tâm hỗ trợ", "help-center",
     "<h1>Trung tâm hỗ trợ</h1><p>Bạn được đổi size miễn phí trong 7 ngày nếu sản phẩm còn nguyên tem mác. Xem bảng size ở trang từng sản phẩm trước khi đặt hàng.</p><p>Cập nhật nội dung trang này trong phần quản trị.</p>"),
    (2, "Về Fashion Store", "about-us",
     "<h1>Về Fashion Store</h1><p>Fashion Store may quần áo tại xưởng ở Sài Gòn và Bảo Lộc, từ lụa tơ tằm, linen và denim. Phụ kiện da được may tay tại Hội An.</p>"),
    (3, "Điều khoản sử dụng", "terms-of-use",
     "<h1>Điều khoản sử dụng</h1><p>Nội dung mẫu. Cập nhật điều khoản của cửa hàng bạn trong phần quản trị.</p>"),
]

# ---------------------------------------------------------------------------
# Inventory (replayed by theme-kit/sample_inventory.py: the ledger always adds up to the stocks)
# ---------------------------------------------------------------------------
PRODUCT_NAMES = {p[0]: p[1] for p in PRODUCTS} | {child: f"{next(p[1] for p in PRODUCTS if p[0] == pid)} {size}" for (pid, size), child in VARIANTS.items()}
PRICES = {p[0]: p[6] for p in PRODUCTS} | {child: next(p[6] for p in PRODUCTS if p[0] == pid) for (pid, size), child in VARIANTS.items()}
HCM, HN, DN, Q1 = 1, 2, 3, 4  # warehouses (1 = the seeded one, renamed)


def inventory_story(i):
    def cost(pid, factor=1.0):
        return unit_cost(PRICES[pid], factor)

    def lines(pids, qty, factor=1.0, note=None):
        return [(pid, qty, cost(pid, factor), note) for pid in pids]

    def out(pids, qty, note=None):
        return [(pid, qty, None, note) for pid in pids]

    V = VARIANTS
    i.warehouse(HCM, "HCM", "Kho tổng TP.HCM", 1)
    i.warehouse(HN, "HN", "Kho Hà Nội", 2, {"contact": "Nguyễn Thu Trang", "phone": "0243 784 5520", "line1": "Số 9 ngõ 82 Dịch Vọng Hậu", "province": 1, "district": 166})
    i.warehouse(DN, "DN", "Kho Đà Nẵng", 3, {"contact": "Trần Quốc Việt", "phone": "0236 382 6611", "line1": "120 Bạch Đằng", "province": 48, "district": 20242})
    i.warehouse(Q1, "Q1", "Kho showroom Quận 1 (đã đóng)", 9, {"contact": "Lý Ngọc Hân", "phone": "028 3822 0099", "line1": "35 Lê Thánh Tôn", "province": 79}, active=False)

    #          id code       name                                tax code      contact             phone            email                           address
    i.supplier(1, "NCC-LBL", "Công ty TNHH Dệt lụa Bảo Lộc", "5800765432", "Trần Thị Hoa", "0263 386 4120", "kinhdoanh@detluabaoloc.example", "86 Trần Phú, Bảo Lộc, Lâm Đồng",
               "Lụa tơ tằm, đặt trước 3 tuần.")
    i.supplier(2, "NCC-CHAM", "Xưởng may Chàm Studio", "0315678901", "Phạm Gia Khánh", "0909 812 455", "xuong@chamstudio.example", "45/2 Tân Kỳ Tân Quý, Tân Phú, TP.HCM")
    i.supplier(3, "NCC-DNM", "Xưởng Denim Sài Gòn", "0316789012", "Lâm Chí Thanh", "0938 220 167", "order@denimsaigon.example", "Lô B4, KCN Tân Tạo, Bình Tân, TP.HCM",
               "Jeans, áo khoác denim; công nợ 30 ngày.")
    i.supplier(4, "NCC-DHA", "Công ty Da thuộc Hội An", "4000345678", "Huỳnh Văn Lộc", "0235 386 1234", "sales@dathuochoian.example", "12 Nguyễn Duy Hiệu, Hội An, Đà Nẵng")
    i.supplier(5, "NCC-MTPV", "HTX Mây tre đan Phú Vinh", "0500567890", "Đinh Thị Lụa", "0243 385 6677", None, "Phú Nghĩa, Chương Mỹ, Hà Nội")
    i.supplier(6, "NCC-TP", "Xưởng may Tân Phú", None, "Võ Văn Bảy", "0918 330 442", None, "Tân Phú, TP.HCM", "Ngừng hợp tác do giao trễ.", active=False)

    clothes = [p[0] for p in PRODUCTS if p[9] and p[9][0] == "S"]
    simple = [p[0] for p in PRODUCTS if not p[9]]

    # Opening balances when the ledger started (the closed showroom still had a few pieces then).
    for pid in sizes_of(*[p[0] for p in PRODUCTS if p[9]]):
        i.opening(HCM, pid, 15, cost(pid))
    for pid in simple:
        i.opening(HCM, pid, 40, cost(pid))
    for pid in sizes_of(*clothes):
        i.opening(HN, pid, 8, cost(pid))
    for pid in simple:
        i.opening(HN, pid, 20, cost(pid))
    for pid in [V[(1, "S")], V[(1, "M")], 21]:
        i.opening(Q1, pid, 3, cost(pid, 0.95))

    D = inv
    i.document(1, D.DOC_RECEIPT, D.PURCHASE, HCM, D.Ago(50, 9), lines(sizes_of(2, 3, 5, 6), 10, 1.05), supplier=2, reference="CS-1021",
               note="Hàng bộ sưu tập Thu Đông")
    i.document(2, D.DOC_RECEIPT, D.PURCHASE, HCM, D.Ago(46, 9), lines(sizes_of(12, 13), 12), supplier=3, reference="DNM-0877")
    i.document(3, D.DOC_TRANSFER, D.TRANSFER, Q1, D.Ago(44, 16), out([V[(1, "S")], V[(1, "M")], 21], 3), to_warehouse=HCM, received=D.Ago(43, 10),
               note="Đóng showroom Quận 1, chuyển hàng về kho tổng")
    i.document(4, D.DOC_RECEIPT, D.PURCHASE, HN, D.Ago(40, 9), lines(sizes_of(1, 4), 6), supplier=1, reference="LBL-2024-118")
    i.document(5, D.DOC_TRANSFER, D.TRANSFER, HCM, D.Ago(36, 14),
               out([V[(pid, size)] for pid in (9, 10, 11) for size in ("M", "L")], 6) + out([V[(16, "39")], V[(16, "40")]], 4) + out([20, 22], 10),
               to_warehouse=DN, received=D.Ago(35, 9), note="Hàng cho kho Đà Nẵng mở bán")
    i.document(6, D.DOC_RECEIPT, D.PURCHASE, HCM, D.Ago(34, 10), lines(sizes_of(16, 17), 8) + lines([21], 15, 1.02) + lines([24], 20), supplier=4,
               reference="DHA-0456")
    i.document(7, D.DOC_ISSUE, D.DAMAGED, HCM, D.Ago(30, 17), [(V[(1, "S")], 1, None, "Lỗi đường may"), (V[(10, "M")], 2, None, "Ố vàng cổ áo")],
               note="Kiểm hàng lỗi cuối tháng")
    i.document(8, D.DOC_ISSUE, D.RETURN_TO_SUPPLIER, HCM, D.Ago(27, 11), out([V[(13, "L")]], 4, "Sai màu wash so với mẫu"), supplier=3)
    i.document(9, D.DOC_RECEIPT, D.PURCHASE, DN, D.Ago(24, 9), lines([22, 20], 15, 1.1), supplier=5, reference="PV-0091",
               status=D.CANCELLED, cancelled=D.Ago(23, 8), cancel_reason="Sai đơn giá, đã lập lại phiếu PN000010")
    i.document(10, D.DOC_RECEIPT, D.PURCHASE, DN, D.Ago(23, 9), lines([22, 20], 15), supplier=5, reference="PV-0091")
    i.document(11, D.DOC_ISSUE, D.GIFT, HN, D.Ago(20, 15), out([23], 3), note="Quà tặng KOL buổi ra mắt bộ sưu tập")
    i.document(12, D.DOC_ISSUE, D.INTERNAL_USE, HCM, D.Ago(16, 10), out([V[(4, "M")]], 1), note="Chụp ảnh lookbook")
    i.document(13, D.DOC_ISSUE, D.DAMAGED, DN, D.Ago(14, 16), out([V[(9, "L")]], 2, "Bung chỉ vai áo"), note="Hàng lỗi phát hiện khi soạn đơn")
    i.document(14, D.DOC_RECEIPT, D.PURCHASE, HCM, D.Ago(12, 9), lines(sizes_of(1), 8, 1.1), supplier=1, reference="LBL-2024-131",
               note="Giá lụa tăng 10%")
    i.document(15, D.DOC_TRANSFER, D.TRANSFER, HCM, D.Ago(9, 14), out([V[(7, "M")], V[(12, "M")], V[(13, "M")]], 4), to_warehouse=HN, received=D.Ago(8, 10))
    i.document(16, D.DOC_RECEIPT, D.OTHER_RECEIPT, HN, D.Ago(4, 10), lines([24], 5), status=D.CANCELLED, cancel_reason="Lập trùng phiếu")
    i.document(17, D.DOC_TRANSFER, D.TRANSFER, HCM, D.Ago(2, 15), out([V[(2, "S")], V[(2, "M")], V[(18, "37")], V[(18, "38")]], 3), to_warehouse=DN,
               status=D.IN_TRANSIT, note="Gửi chành xe, dự kiến tới sau 2 ngày")
    i.document(18, D.DOC_RECEIPT, D.PURCHASE, HCM, D.Ago(1, 9), lines(sizes_of(5, 6), 10, 1.05), supplier=2, reference="CS-1102", status=D.PENDING,
               note="Chờ QC kiểm hàng")
    i.document(19, D.DOC_ISSUE, D.DAMAGED, HCM, D.Ago(1, 17), out([V[(15, "XL")]], 1, "Rách túi quần"), status=D.DRAFT)

    i.count(1, HN, D.Ago(18, 7), differences={V[(10, "L")]: (-1, "Thiếu 1 áo, nghi nhầm size"), V[(10, "XL")]: (1, "Thừa 1 áo"), 24: (-1, "Mất tem")},
            completed=D.Ago(18, 12), note="Kiểm kê định kỳ")
    i.count(2, HCM, D.Ago(6, 7), products=[21, 24, V[(17, "40")], V[(17, "41")]], differences={21: (-1, "Trầy góc, chuyển hàng lỗi")},
            completed=D.Ago(6, 10), note="Kiểm hàng da giá trị cao")
    i.count(3, DN, D.Ago(1, 7), differences={V[(9, "M")]: (-1, None)}, uncounted=[20, 22], status=D.COUNTING, note="Đang đếm kho Đà Nẵng")

    # Reorder levels: a low-stock alert shows when what can be sold falls to the level.
    for pid in sizes_of(*[p[0] for p in PRODUCTS if p[9]]):
        i.min_quantity(HCM, pid, 5)
    for pid in simple:
        i.min_quantity(HCM, pid, 10)
        i.min_quantity(HN, pid, 5)
    for pid in sizes_of(*clothes):
        i.min_quantity(HN, pid, 8 if pid in (V[(10, "M")], V[(10, "L")]) else 3)  # best sellers keep more
    for pid in [V[(pid, size)] for pid in (9, 10, 11) for size in ("M", "L")] + [20, 22]:
        i.min_quantity(DN, pid, 5)


# ---------------------------------------------------------------------------
# Dialects
# ---------------------------------------------------------------------------
DIALECTS = {
    "postgres": {"file": "ResetToSampleData_Postgres.sql", "q": lambda n: f'"{n}"', "table": lambda t: f'"{t}"',
                 "true": "true", "false": "false", "nstr": ""},
}

DELETE_ORDER = [
    "t_vibecommerce_inventory_stock_reservations", "t_vibecommerce_inventory_stock_movements", "t_vibecommerce_inventory_stock_count_items", "t_vibecommerce_inventory_stock_counts",
    "t_vibecommerce_inventory_stock_document_items", "t_vibecommerce_inventory_stock_documents", "t_vibecommerce_inventory_product_components",
    "t_vibecommerce_inventory_product_back_in_stock_subscriptions", "t_vibecommerce_cms_menu_items", "t_vibecommerce_core_entities", "t_vibecommerce_shopping_cart_cart_items",
    "t_vibecommerce_checkouts_checkout_items", "t_vibecommerce_checkouts_checkouts", "t_vibecommerce_wish_list_wish_list_items", "t_vibecommerce_wish_list_wish_lists",
    "t_vibecommerce_payments_payments", "t_vibecommerce_shipments_shipment_items", "t_vibecommerce_shipments_shipments", "t_vibecommerce_pricing_cart_rule_usages",
    "t_vibecommerce_pricing_cart_rules", "t_vibecommerce_orders_order_histories", "t_vibecommerce_orders_return_requests", "t_vibecommerce_orders_order_items", "t_vibecommerce_orders_orders",
    "t_vibecommerce_inventory_stocks", "t_vibecommerce_product_comparison_comparing_products", "t_vibecommerce_catalog_product_attribute_values",
    "t_vibecommerce_catalog_product_option_combinations", "t_vibecommerce_catalog_product_option_values", "t_vibecommerce_catalog_product_attributes",
    "t_vibecommerce_catalog_product_attribute_groups", "t_vibecommerce_catalog_product_media", "t_vibecommerce_catalog_product_categories", "t_vibecommerce_catalog_product_links",
    "t_vibecommerce_catalog_product_price_histories", "t_vibecommerce_catalog_products", "t_vibecommerce_catalog_categories", "t_vibecommerce_news_news_items", "t_vibecommerce_core_media",
    "t_vibecommerce_catalog_brands", "t_vibecommerce_catalog_product_template_product_attributes", "t_vibecommerce_catalog_product_templates", "t_vibecommerce_cms_pages",
    "t_vibecommerce_core_widget_placements", "t_vibecommerce_core_widget_instances", "t_vibecommerce_reviews_replies", "t_vibecommerce_reviews_reviews",
]


class Raw(str):
    """A value emitted verbatim (already rendered for the dialect)."""


class Ts:
    """A DateTimeOffset value."""



def unit_cost(price, factor=1.0):
    """Sample purchase cost: 60% of the selling price (times a factor: purchase prices move), rounded to 1,000 VND."""
    return round(price * 0.6 * factor / 1000) * 1000


class Bool:
    def __init__(self, v):
        self.v = v


class Money:
    def __init__(self, v):
        self.v = v


def render(value, d, name):
    if value is None:
        return "NULL"
    if isinstance(value, Raw):
        return value
    if isinstance(value, Bool):
        return DIALECTS[name]["true"] if value.v else DIALECTS[name]["false"]
    if isinstance(value, Money):
        return f"{value.v:.2f}"
    if isinstance(value, Ts):
        return "'" + TS.replace("T", " ") + "'"
    if isinstance(value, int):
        return str(value)
    text = str(value).replace("'", "''")
    return f"{d['nstr']}'{text}'"


def json_literal(obj):
    # Doubled braces: ExecuteSqlRaw treats { } as format placeholders.
    text = json.dumps(obj, ensure_ascii=False, separators=(",", ":"))
    return text.replace("{", "{{").replace("}", "}}").replace("'", "''")


def build_rows():
    rows = {}  # table -> (columns, [values])

    def add(table, cols, values):
        rows.setdefault(table, (cols, []))[1].append(values)

    inventory = inv.Inventory(add, Raw, Bool, Ts(), ADMIN_ID)

    media_ids = {}
    for i, key in enumerate(sorted(CREDITS), start=1):
        media_ids[key] = i
        add("t_vibecommerce_core_media", ["Id", "Caption", "FileSize", "FileName", "MediaType"], [i, None, 0, key, 1])  # 1 = MediaType.Image

    category_media = {}
    for cid, (file, _source) in category_image_files().items():
        category_media[cid] = media_ids[file] = len(media_ids) + 1
        add("t_vibecommerce_core_media", ["Id", "Caption", "FileSize", "FileName", "MediaType"], [media_ids[file], None, 0, file, 1])
    for *_, (file, _source), _cats, _price, _short, _desc, _parts in COMBOS:
        media_ids[file] = len(media_ids) + 1
        add("t_vibecommerce_core_media", ["Id", "Caption", "FileSize", "FileName", "MediaType"], [media_ids[file], None, 0, file, 1])

    def media(key):
        return media_ids[f"fashionstore-{key}.jpg"]

    entity_id = 0
    entity_for_category = {}
    for cid, name, slug, parent, order in CATEGORIES:
        add("t_vibecommerce_catalog_categories",
            ["Id", "Name", "Slug", "MetaTitle", "MetaKeywords", "MetaDescription", "Description", "DisplayOrder",
             "IsPublished", "IncludeInMenu", "IsDeleted", "ParentId", "ThumbnailImageId"],
            [cid, name, slug, None, None, None, None, order, Bool(True), Bool(True), Bool(False), parent, category_media[cid]])
        entity_id += 1
        entity_for_category[cid] = entity_id
        add("t_vibecommerce_core_entities", ["Id", "Slug", "Name", "EntityId", "EntityTypeId"], [entity_id, slug, name, cid, "Category"])

    for bid, name, slug in BRANDS:
        add("t_vibecommerce_catalog_brands", ["Id", "Name", "Slug", "Description", "IsPublished", "IsDeleted"],
            [bid, name, slug, None, Bool(True), Bool(False)])
        entity_id += 1
        add("t_vibecommerce_core_entities", ["Id", "Slug", "Name", "EntityId", "EntityTypeId"], [entity_id, slug, name, bid, "Brand"])

    review_stats = {}
    for pid, rating, *_ in REVIEWS:
        count, total = review_stats.get(pid, (0, 0))
        review_stats[pid] = (count + 1, total + rating)

    product_cols = ["Id", "StockTrackingIsEnabled", "Name", "Slug", "MetaTitle", "MetaKeywords", "MetaDescription",
                    "IsPublished", "PublishedOn", "IsDeleted", "CreatedById", "CreatedOn", "LatestUpdatedOn",
                    "LatestUpdatedById", "ShortDescription", "Description", "Specification", "Price", "OldPrice",
                    "SpecialPrice", "SpecialPriceStart", "SpecialPriceEnd", "HasOptions", "IsVisibleIndividually",
                    "IsFeatured", "IsCallForPricing", "IsAllowToOrder", "StockQuantity", "Sku", "Gtin",
                    "NormalizedName", "DisplayOrder", "VendorId", "ThumbnailImageId", "ReviewsCount",
                    "RatingAverage", "BrandId", "TaxClassId"]
    pc_id = 0
    child_id = 100
    combo_id = 0
    option_value_id = 0
    link_id = 0

    def product_row(pid, name, slug, short, desc, spec, price, old, has_options, visible, featured, stock, sku,
                    normalized, order, thumb, count, rating, brand, published_on):
        return [pid, Bool(True), name, slug, None, None, None, Bool(True), published_on, Bool(False), ADMIN_ID, Ts(),
                Ts(), ADMIN_ID, short, desc, spec, Money(price), Money(old) if old else None, None, None, None,
                Bool(has_options), Bool(visible), Bool(featured), Bool(False), Bool(True), stock, sku, None,
                normalized, order, None, thumb, count, rating, brand, TAX_CLASS_ID]

    def stock_rows(pid, qty):
        add("t_vibecommerce_catalog_product_price_histories",
            ["Id", "ProductId", "CreatedById", "CreatedOn", "Price", "OldPrice", "SpecialPrice", "SpecialPriceStart",
             "SpecialPriceEnd"],
            [pid, pid, ADMIN_ID, Ts(), Money(PRICE[pid][0]), Money(PRICE[pid][1]) if PRICE[pid][1] else None,
             None, None, None])
        if qty:
            inventory.tracked.add(pid)  # stock itself comes from the inventory story (StockQuantity is set from it below)

    PRICE = {}
    for (pid, name, slug, img, cats, brand, price, old, featured, sizes, material, care, short, desc) in PRODUCTS:
        count, total = review_stats.get(pid, (0, 0))
        rating = Raw(f"{total / count:.1f}") if count else None
        spec = (f"<table><tbody><tr><td>Chất liệu</td><td>{material}</td></tr>"
                f"<tr><td>Bảo quản</td><td>{care}</td></tr></tbody></table>")
        short_html, desc_html = f"<p>{short}</p>", f"<p>{desc}</p>"
        PRICE[pid] = (price, old)
        # Parents with sizes carry no stock themselves; each size (child product) has its own.
        add("t_vibecommerce_catalog_products", product_cols, product_row(
            pid, name, slug, short_html, desc_html, spec, price, old, bool(sizes), True, featured,
            0 if sizes else 60, f"FS-{pid:03d}", None if sizes else name.upper(), pid, media(img), count, rating,
            brand, Ts()))
        entity_id += 1
        add("t_vibecommerce_core_entities", ["Id", "Slug", "Name", "EntityId", "EntityTypeId"], [entity_id, slug, name, pid, "Product"])
        for cid in cats:
            pc_id += 1
            add("t_vibecommerce_catalog_product_categories", ["Id", "IsFeaturedProduct", "DisplayOrder", "CategoryId", "ProductId"],
                [pc_id, Bool(featured), 0, cid, pid])
        add("t_vibecommerce_catalog_product_media", ["Id", "ProductId", "MediaId", "DisplayOrder"], [pid, pid, media(img), 0])
        stock_rows(pid, 0 if sizes else 60)

        if not sizes:
            continue
        option_value_id += 1
        values = [{"Key": s, "Display": s} for s in sizes]
        add("t_vibecommerce_catalog_product_option_values", ["Id", "OptionId", "ProductId", "Value", "DisplayType", "SortIndex"],
            [option_value_id, SIZE_OPTION_ID, pid, Raw("@@JSON@@" + json_literal(values)), "text", 0])
        for size in sizes:
            child_id += 1
            assert VARIANTS[(pid, size)] == child_id
            PRICE[child_id] = (price, old)
            add("t_vibecommerce_catalog_products", product_cols, product_row(
                child_id, f"{name} {size}", f"{slug}-{size.lower()}", short_html, desc_html, None, price, old,
                False, False, False, 25, f"FS-{pid:03d}-{size}", size, 0, media(img), 0, None, None, Ts()))
            combo_id += 1
            add("t_vibecommerce_catalog_product_option_combinations", ["Id", "ProductId", "OptionId", "Value", "SortIndex"],
                [combo_id, child_id, SIZE_OPTION_ID, size, 0])
            link_id += 1
            add("t_vibecommerce_catalog_product_links", ["Id", "ProductId", "LinkedProductId", "LinkType"], [link_id, pid, child_id, 1])  # 1 = Super (variation)
            stock_rows(child_id, 25)

    for pid, name, slug, (file, _source), cats, price, short, desc, parts in COMBOS:
        contents = "".join(f"<li>{units} × {PRODUCT_NAMES[c]}</li>" for c, units in parts)
        PRICE[pid] = (price, None)
        add("t_vibecommerce_catalog_products", product_cols, product_row(
            pid, name, slug, f"<p>{short}</p>", f"<p>{desc}</p>", f"<p>Trong combo:</p><ul>{contents}</ul>", price, None, False, True,
            False, 0, f"FS-{pid:03d}", name.upper(), pid, media_ids[file], 0, None, None, Ts()))
        entity_id += 1
        add("t_vibecommerce_core_entities", ["Id", "Slug", "Name", "EntityId", "EntityTypeId"], [entity_id, slug, name, pid, "Product"])
        for cid in cats:
            pc_id += 1
            add("t_vibecommerce_catalog_product_categories", ["Id", "IsFeaturedProduct", "DisplayOrder", "CategoryId", "ProductId"],
                [pc_id, Bool(False), 0, cid, pid])
        add("t_vibecommerce_catalog_product_media", ["Id", "ProductId", "MediaId", "DisplayOrder"], [pid, pid, media_ids[file], 0])
        stock_rows(pid, 0)
        inventory.combo(pid, parts)

    inventory_story(inventory)
    inventory.build()
    stock_column = product_cols.index("StockQuantity")
    for product in rows["t_vibecommerce_catalog_products"][1]:
        product[stock_column] = inventory.sellable(product[0])

    # Related products ("Phối cùng"): each product links to the next one in the same last category.
    by_cat = {}
    for p in PRODUCTS:
        by_cat.setdefault(p[4][-1], []).append(p[0])
    for ids in by_cat.values():
        for a, b in zip(ids, ids[1:] + ids[:1]):
            if a != b:
                link_id += 1
                add("t_vibecommerce_catalog_product_links", ["Id", "ProductId", "LinkedProductId", "LinkType"], [link_id, a, b, 2])  # 2 = Related (1 = Super/variation)

    page_entity = {}
    for pid, name, slug, body in PAGES:
        add("t_vibecommerce_cms_pages",
            ["Id", "Name", "Slug", "MetaTitle", "MetaKeywords", "MetaDescription", "IsPublished", "PublishedOn",
             "IsDeleted", "CreatedById", "CreatedOn", "LatestUpdatedOn", "LatestUpdatedById", "Body"],
            [pid, name, slug, None, None, None, Bool(True), None, Bool(False), ADMIN_ID, Ts(), Ts(), ADMIN_ID, body])
        entity_id += 1
        page_entity[pid] = entity_id
        add("t_vibecommerce_core_entities", ["Id", "Slug", "Name", "EntityId", "EntityTypeId"], [entity_id, slug, name, pid, "Page"])

    menu_cols = ["Id", "ParentId", "MenuId", "EntityId", "CustomLink", "Name", "DisplayOrder"]
    menu_id = 0
    for order, (cid, name, _slug, parent, _o) in enumerate(c for c in CATEGORIES if c[3] is None):
        menu_id += 1
        add("t_vibecommerce_cms_menu_items", menu_cols, [menu_id, None, 2, entity_for_category[cid], None, name, order])
    for order, (pid, name, _slug, _body) in enumerate(PAGES):
        menu_id += 1
        add("t_vibecommerce_cms_menu_items", menu_cols, [menu_id, None, 1, page_entity[pid], None, name, order])

    widget_cols = ["Id", "Name", "CreatedOn", "LatestUpdatedOn", "PublishStart", "PublishEnd", "WidgetId", "Data", "HtmlData"]
    placement_cols = ["Id", "WidgetInstanceId", "WidgetZoneId", "DisplayOrder"]  # a widget may sit in several zones

    def widget(wid, name, widget_type, zone, order, data):
        add("t_vibecommerce_core_widget_instances", widget_cols, [wid, name, Ts(), Ts(), Ts(), None, widget_type, data, None])
        add("t_vibecommerce_core_widget_placements", placement_cols, [wid, wid, zone, order])
    slides = [{"Image": f"fashionstore-{img}.jpg", "ImageUrl": None, "Caption": cap, "SubCaption": sub,
               "LinkText": link, "TargetUrl": url} for img, cap, sub, link, url in CAROUSEL]
    widget(1, "Bộ sưu tập trang chủ", "CarouselWidget", 1, 0, Raw("@@JSON@@" + json_literal(slides)))
    for order, (wid, name, cat, number, order_by) in enumerate(PRODUCT_WIDGETS):
        data = {"NumberOfProducts": number, "CategoryId": cat, "OrderBy": order_by, "FeaturedOnly": False}
        widget(wid, name, "ProductWidget", 2, order, Raw("@@JSON@@" + json_literal(data)))

    for rid, (pid, rating, title, comment, reviewer) in enumerate(REVIEWS, start=1):
        add("t_vibecommerce_reviews_reviews",
            ["Id", "UserId", "Title", "Comment", "Rating", "ReviewerName", "Status", "CreatedOn", "EntityTypeId",
             "EntityId"],
            [rid, ADMIN_ID, title, comment, rating, reviewer, 5, Ts(), "Product", pid])

    return rows, inventory


INSERT_ORDER = [
    "t_vibecommerce_core_media", "t_vibecommerce_catalog_categories", "t_vibecommerce_catalog_brands", "t_vibecommerce_core_entities", "t_vibecommerce_catalog_products", "t_vibecommerce_catalog_product_categories",
    "t_vibecommerce_catalog_product_media", "t_vibecommerce_catalog_product_option_values", "t_vibecommerce_catalog_product_option_combinations", "t_vibecommerce_catalog_product_links",
    "t_vibecommerce_catalog_product_price_histories", *inv.INSERT_TABLES,
    "t_vibecommerce_cms_pages", "t_vibecommerce_cms_menu_items", "t_vibecommerce_core_widget_instances", "t_vibecommerce_core_widget_placements", "t_vibecommerce_reviews_reviews",
]


def emit(name, rows, inventory):
    d = DIALECTS[name]
    q, table = d["q"], d["table"]
    out = []

    for t in DELETE_ORDER:
        if t == "t_vibecommerce_catalog_categories":
            # Detach children first (self-referencing foreign key).
            out.append(f"UPDATE {table(t)} SET {q('ParentId')} = NULL;")
        out.append(f"DELETE FROM {table(t)};")
    # Suppliers and warehouses (the seeded warehouse 1 is kept and renamed; vendors' warehouses are left alone).
    out.extend(inventory.statements(q, table, lambda v: render(v, d, name)))

    for t in INSERT_ORDER:
        cols, values = rows[t]
        col_sql = ", ".join(q(c) for c in cols)
        lines = []
        for vals in values:
            rendered = []
            for v in vals:
                if isinstance(v, Raw) and v.startswith("@@JSON@@"):
                    rendered.append(f"{d['nstr']}'{v[len('@@JSON@@'):]}'")
                else:
                    rendered.append(render(v, d, name))
            stmt = f"INSERT INTO {table(t)} ({col_sql}) VALUES ({', '.join(rendered)})"
            lines.append(stmt + ";")
        out.extend(lines)
        # Rows are inserted with explicit ids: move the identity sequence past them.
        sequence = f"pg_get_serial_sequence('{table(t)}', 'Id')"
        out.append(f"SELECT pg_catalog.setval({sequence}, {max(v[0] for v in values)}, true);")

    # Prices are in VND.
    for key, value in (("Global.CurrencyCulture", "vi-VN"), ("Global.CurrencyDecimalPlace", "0")):
        stmt = f"UPDATE {table('t_vibecommerce_core_app_settings')} SET {q('Value')} = {d['nstr']}'{value}' WHERE {q('Id')} = {d['nstr']}'{key}'"
        out.append(stmt + ";")

    return "\n".join(out) + "\n"


def main():
    rows, inventory = build_rows()
    OUT.mkdir(parents=True, exist_ok=True)
    for name, d in DIALECTS.items():
        (OUT / d["file"]).write_text(emit(name, rows, inventory), encoding="utf-8")

    images_out = OUT / "Images"
    if images_out.exists():
        shutil.rmtree(images_out)
    shutil.copytree(IMAGES_SRC, images_out)
    for file, source in copied_image_files():
        shutil.copyfile(IMAGES_SRC / source, images_out / file)

    lines = ["# Fashion Store sample images", "",
             "All photos are from [Unsplash](https://unsplash.com) and used under the "
             "[Unsplash License](https://unsplash.com/license) (free for commercial use, no attribution required). "
             "Credits are listed as a courtesy to the photographers.", "",
             "| File | Photographer | Source |", "|---|---|---|"]
    for file, c in sorted(CREDITS.items()):
        lines.append(f"| {file} | {c['photographer']} | {c['url']} |")
    for file, source in sorted(copied_image_files()):
        c = CREDITS[source]
        lines.append(f"| {file} (copy of {source}) | {c['photographer']} | {c['url']} |")
    (OUT / "CREDITS.md").write_text("\n".join(lines) + "\n", encoding="utf-8")
    print(f"wrote {OUT.relative_to(REPO)} ({len(PRODUCTS) + len(COMBOS)} products, {len(CREDITS) + len(copied_image_files())} images, "
          f"{len(rows[inv.MOVEMENTS][1])} stock ledger rows)")


if __name__ == "__main__":
    main()
