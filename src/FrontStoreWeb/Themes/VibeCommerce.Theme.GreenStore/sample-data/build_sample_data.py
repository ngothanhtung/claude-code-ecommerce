#!/usr/bin/env python3
"""
Generates the "GreenStore" sample data set (Vietnamese produce store) for the SampleData module.

Output: src/Core/Modules/VibeCommerce.Module.SampleData/SampleContent/GreenStore/
  ResetToSampleData_Postgres.sql   one statement per line (PostgreSQL is the only supported database)
  CREDITS.md                       Unsplash attribution
  Images/                          copied from ./images (Unsplash License photos)

Run: python3 src/FrontStoreWeb/Themes/VibeCommerce.Theme.GreenStore/sample-data/build_sample_data.py

Notes
- SqlRepository runs every statement through EF Core ExecuteSqlRaw, which treats { } as format
  placeholders. Literal braces (widget JSON) are therefore doubled, as in the upstream samples.
- Prices are in VND; the script also switches the store currency to vi-VN with 0 decimals
  (the running app picks that up after a restart).
"""
import json
import shutil
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[4]
OUT = REPO / "src/Core/Modules/VibeCommerce.Module.SampleData/SampleContent/GreenStore"
IMAGES_SRC = HERE / "images"
CREDITS = json.loads((HERE / "unsplash-credits.json").read_text(encoding="utf-8"))

ADMIN_ID = 10          # admin@vibecommerce.com (seeded)
WAREHOUSE_ID = 1       # Default warehouse (seeded)
TAX_CLASS_ID = 1       # Standard VAT (seeded)
TS = "2025-01-01T08:00:00+07:00"  # must be in the past: widgets use it as PublishStart

# ---------------------------------------------------------------------------
# Data
# ---------------------------------------------------------------------------
CATEGORIES = [
    # id, name, slug, parent, display order (CategoryMenuViewComponent sorts DESCENDING: higher shows first)
    (1, "Rau ăn lá", "rau-an-la", None, 4),
    (2, "Rau củ", "rau-cu", None, 3),
    (3, "Trái cây", "trai-cay", None, 2),
    (4, "Nấm", "nam", None, 1),
    (5, "Gia vị tươi", "gia-vi-tuoi", None, 0),
    (6, "Trái cây Việt", "trai-cay-viet", 3, 1),
    (7, "Trái cây nhập khẩu", "trai-cay-nhap-khau", 3, 0),
]

# Category thumbnails: a copy of one product photo per category, saved as greenstore-category-<slug>.jpg with its own
# media row (the back office renames a category's media row when its image is replaced, and deleting a product image
# deletes the file, so neither may be shared with a product).
CATEGORY_IMAGES = {1: "kale", 2: "carrots", 3: "mango", 4: "shiitake-mushrooms", 5: "red-chili-peppers", 6: "dragon-fruit", 7: "grapes"}


def category_image_files():
    """Category id -> (thumbnail file name, source photo in ./images)."""
    return {cid: (f"greenstore-category-{slug}.jpg", f"greenstore-{CATEGORY_IMAGES[cid]}.jpg") for cid, _name, slug, *_ in CATEGORIES}

BRANDS = [  # shown as "Nhà vườn" in the Green Store theme filters
    (1, "Nông trại Đà Lạt", "nong-trai-da-lat"),
    (2, "HTX Mộc Châu", "htx-moc-chau"),
    (3, "Vườn miền Tây", "vuon-mien-tay"),
    (4, "Nông sản Tây Nguyên", "nong-san-tay-nguyen"),
    (5, "Hàng nhập khẩu", "hang-nhap-khau"),
]

# id, name, slug, image key, categories, brand, price, old price, featured, origin, storage, short, description
PRODUCTS = [
    (1, "Cải bó xôi Đà Lạt (300g)", "cai-bo-xoi-da-lat", "spinach", [1], 1, 25000, None, True, "Đà Lạt, Lâm Đồng", "Ngăn mát 2 đến 4 ngày",
     "Lá dày, xanh đậm, cắt buổi sáng và giao trong ngày.", "Cải bó xôi trồng nhà kính ở Đà Lạt, hợp xào tỏi, nấu canh hoặc xay sinh tố. Rửa nhẹ dưới vòi nước, để ráo trước khi cất tủ lạnh."),
    (2, "Xà lách Romaine thủy canh (300g)", "xa-lach-romaine-thuy-canh", "lettuce", [1], 1, 22000, None, False, "Đà Lạt, Lâm Đồng", "Ngăn mát 3 đến 5 ngày",
     "Giòn, ngọt nhẹ, trồng thủy canh không đất.", "Xà lách Romaine thủy canh sạch đất cát, chỉ cần tráng qua nước là dùng được cho salad, cuốn hoặc kẹp bánh mì."),
    (3, "Cải kale xoăn (300g)", "cai-kale-xoan", "kale", [1], 1, 39000, 45000, False, "Đà Lạt, Lâm Đồng", "Ngăn mát 4 đến 6 ngày",
     "Lá xoăn giàu chất xơ, hợp salad và sinh tố xanh.", "Cải kale xoăn trồng hữu cơ. Bỏ cọng cứng, xé nhỏ lá rồi bóp nhẹ với chút dầu ô liu để lá mềm hơn khi làm salad."),
    (4, "Bắp cải trái tim (1 kg)", "bap-cai-trai-tim", "cabbage", [1], 1, 28000, None, False, "Đà Lạt, Lâm Đồng", "Ngăn mát 1 đến 2 tuần",
     "Bắp chắc, lá mỏng, vị ngọt tự nhiên.", "Bắp cải trái tim Đà Lạt, phù hợp luộc, xào, muối dưa hoặc nấu canh thịt bằm."),
    (5, "Bông cải xanh (500g)", "bong-cai-xanh", "broccoli", [1], 1, 45000, None, True, "Đà Lạt, Lâm Đồng", "Ngăn mát 3 đến 5 ngày",
     "Hoa nhỏ, xanh đều, không bị úa vàng.", "Bông cải xanh thu hoạch khi hoa còn búp chặt. Ngâm nước muối loãng 10 phút trước khi chế biến để làm sạch."),
    (6, "Cà rốt Đà Lạt (1 kg)", "ca-rot-da-lat", "carrots", [2], 1, 32000, None, True, "Đà Lạt, Lâm Đồng", "Ngăn mát 2 đến 3 tuần",
     "Củ thẳng, màu cam đậm, ăn sống vẫn ngọt.", "Cà rốt Đà Lạt nhổ kèm lá để giữ độ tươi. Hợp ép nước, nấu súp, kho thịt hoặc làm đồ chua."),
    (7, "Cà chua beef (1 kg)", "ca-chua-beef", "tomatoes", [2], 1, 38000, 45000, True, "Đà Lạt, Lâm Đồng", "Nhiệt độ phòng 3 đến 5 ngày",
     "Quả to, thịt dày, ít hạt.", "Cà chua beef chín cây, phù hợp làm salad, sốt cà hoặc nướng. Không nên cất tủ lạnh khi quả chưa chín hẳn."),
    (8, "Khoai tây Đà Lạt (1 kg)", "khoai-tay-da-lat", "potatoes", [2], 1, 30000, None, False, "Đà Lạt, Lâm Đồng", "Nơi khô thoáng 2 đến 3 tuần",
     "Củ đều, ruột vàng, bở khi nấu.", "Khoai tây Đà Lạt dùng chiên, nghiền, hầm hoặc nấu súp. Bảo quản nơi tối để khoai không mọc mầm."),
    (9, "Ớt chuông đỏ (500g)", "ot-chuong-do", "bell-peppers", [2], 1, 55000, None, False, "Đà Lạt, Lâm Đồng", "Ngăn mát 1 tuần",
     "Quả bóng, vỏ dày, vị ngọt, không cay.", "Ớt chuông đỏ trồng nhà kính, ăn sống, xào hoặc nướng đều ngon."),
    (10, "Dưa leo baby (500g)", "dua-leo-baby", "cucumber", [2], 2, 20000, None, False, "Mộc Châu, Sơn La", "Ngăn mát 4 đến 6 ngày",
     "Quả nhỏ, giòn, vỏ mỏng, ít hạt.", "Dưa leo baby Mộc Châu ăn kèm cơm, làm salad hoặc muối chua nhanh."),
    (11, "Bí đỏ hồ lô (1 kg)", "bi-do-ho-lo", "pumpkin-vegetable", [2], 2, 26000, None, False, "Mộc Châu, Sơn La", "Nơi khô thoáng 1 tháng",
     "Ruột vàng đậm, bở và ngọt.", "Bí đỏ hồ lô hợp nấu canh, nấu súp kem hoặc hấp cho bé ăn dặm."),
    (12, "Dâu tây Đà Lạt (250g)", "dau-tay-da-lat", "strawberries", [3, 6], 1, 89000, 105000, True, "Đà Lạt, Lâm Đồng", "Ngăn mát 2 đến 3 ngày",
     "Quả đỏ đều, thơm, chua ngọt.", "Dâu tây Đà Lạt hái vào sáng sớm và đóng hộp ngay tại vườn. Chỉ rửa ngay trước khi ăn để quả không bị úng."),
    (13, "Xoài cát Hòa Lộc (1 kg)", "xoai-cat-hoa-loc", "mango", [3, 6], 3, 85000, None, True, "Cái Bè, Tiền Giang", "Nhiệt độ phòng đến khi chín, sau đó ngăn mát",
     "Thịt vàng, mịn, ngọt thơm đặc trưng.", "Xoài cát Hòa Lộc giao lúc vừa chín tới. Để thêm 1 đến 2 ngày ở nhiệt độ phòng nếu bạn thích vị ngọt đậm hơn."),
    (14, "Thanh long ruột đỏ (1 kg)", "thanh-long-ruot-do", "dragon-fruit", [3, 6], 3, 45000, None, False, "Hàm Thuận Bắc, Bình Thuận", "Ngăn mát 1 tuần",
     "Ruột đỏ tím, ngọt mát, nhiều nước.", "Thanh long ruột đỏ ăn trực tiếp, làm sinh tố hoặc trộn sữa chua."),
    (15, "Bơ sáp Đắk Lắk (1 kg)", "bo-sap-dak-lak", "avocado", [3, 6], 4, 65000, None, False, "Krông Pắc, Đắk Lắk", "Nhiệt độ phòng đến khi chín, sau đó ngăn mát",
     "Cơm vàng, dẻo, béo ngậy.", "Bơ sáp giao khi còn hơi cứng. Bơ chín khi bóp nhẹ thấy mềm đều, thường sau 2 đến 3 ngày."),
    (16, "Chuối già Nam Mỹ (1 nải)", "chuoi-gia-nam-my", "bananas", [3, 6], 3, 35000, None, False, "Long An", "Nhiệt độ phòng 3 đến 5 ngày",
     "Nải đều, vỏ vàng sáng, ngọt dịu.", "Chuối già Nam Mỹ trồng tại Long An, hợp ăn sáng, làm bánh hoặc sinh tố."),
    (17, "Táo Envy New Zealand (1 kg)", "tao-envy-new-zealand", "apples", [3, 7], 5, 159000, 189000, True, "New Zealand", "Ngăn mát 2 đến 3 tuần",
     "Giòn, ngọt đậm, ít chua.", "Táo Envy nhập khẩu từ New Zealand, giòn và thơm, để lâu không bị thâm."),
    (18, "Nho đen không hạt Úc (500g)", "nho-den-khong-hat-uc", "grapes", [3, 7], 5, 125000, None, False, "Úc", "Ngăn mát 5 đến 7 ngày",
     "Quả chắc, không hạt, ngọt sắc.", "Nho đen không hạt nhập khẩu từ Úc. Giữ nguyên chùm trong túi khi cất tủ lạnh để nho không bị rụng."),
    (19, "Nấm đông cô tươi (200g)", "nam-dong-co-tuoi", "shiitake-mushrooms", [4], 1, 42000, None, False, "Đà Lạt, Lâm Đồng", "Ngăn mát 4 đến 6 ngày",
     "Mũ nấm dày, thơm, giòn dai.", "Nấm đông cô tươi hợp xào, nấu lẩu hoặc kho chay. Lau sạch bằng khăn ẩm thay vì ngâm nước lâu."),
    (20, "Nấm mỡ trắng (200g)", "nam-mo-trang", "button-mushrooms", [4], 1, 35000, None, False, "Đà Lạt, Lâm Đồng", "Ngăn mát 3 đến 5 ngày",
     "Mũ trắng, chắc, vị ngọt nhẹ.", "Nấm mỡ trắng dùng nấu súp kem, xào bơ tỏi hoặc nướng."),
    (21, "Tỏi Lý Sơn (250g)", "toi-ly-son", "garlic", [5], None, 48000, None, False, "Lý Sơn, Quảng Ngãi", "Nơi khô thoáng 1 đến 2 tháng",
     "Tép nhỏ, thơm nồng, cay nhẹ.", "Tỏi Lý Sơn trồng trên cát biển đảo, mùi thơm đặc trưng khi phi vàng."),
    (22, "Gừng sẻ (200g)", "gung-se", "ginger-root", [5], 4, 18000, None, False, "Gia Lai", "Nơi khô thoáng 2 tuần",
     "Củ nhỏ, cay ấm, nhiều xơ thơm.", "Gừng sẻ dùng pha trà, kho cá hoặc làm nước chấm."),
    (23, "Ớt hiểm (100g)", "ot-hiem", "red-chili-peppers", [5], 3, 15000, None, False, "Tiền Giang", "Ngăn mát 1 tuần",
     "Quả nhỏ, rất cay, màu đỏ tươi.", "Ớt hiểm miền Tây, hợp làm nước mắm chấm, muối ớt hoặc ngâm giấm."),
    (24, "Chanh không hạt (500g)", "chanh-khong-hat", "limes", [5], 3, 22000, None, False, "Long An", "Ngăn mát 1 đến 2 tuần",
     "Vỏ mỏng, mọng nước, không hạt.", "Chanh không hạt Long An, vắt nước nhiều, thơm, không đắng vỏ."),
]

# product id -> (rating, title, comment, reviewer)
REVIEWS = [
    (12, 5, "Dâu rất tươi", "Dâu đỏ đều, không có quả dập. Sẽ đặt tiếp.", "Minh Anh"),
    (13, 5, "Xoài ngon", "Xoài chín vừa, ngọt thơm đúng vị Hòa Lộc.", "Thu Hà"),
    (6, 4, "Cà rốt ngọt", "Cà rốt giòn, ngọt. Giao nhanh trong buổi sáng.", "Quốc Bảo"),
]

CAROUSEL = [  # image key, caption, sub caption, link text, target
    ("vegetable-market-stall", "Rau củ hái sáng nay", "Từ nhà vườn tới bếp trong ngày", "Mua rau ăn lá", "/rau-an-la"),
    ("tropical-fruits", "Trái cây theo mùa", "Xoài, thanh long, dâu tây đang ngon", "Xem trái cây", "/trai-cay"),
    ("vegetable-harvest-basket", "Rau củ cho cả tuần", "Cà rốt, bí đỏ, khoai tây Đà Lạt", "Xem rau củ", "/rau-cu"),
]

PRODUCT_WIDGETS = [  # id, name, category id, number, order by
    (2, "Mới về hôm nay", None, 8, "Newest"),
    (3, "Đang giảm giá", None, 4, "Discount"),
    (4, "Rau ăn lá", 1, 4, "Newest"),
    (5, "Trái cây theo mùa", 3, 4, "Newest"),
]

PAGES = [  # id, name, slug, body
    (1, "Trung tâm hỗ trợ", "help-center",
     "<h1>Trung tâm hỗ trợ</h1><p>Đặt hàng trước 10 giờ sáng để nhận trong ngày. Nếu rau củ bị dập úng khi nhận, hãy chụp ảnh và gửi cho chúng tôi để được đổi ngay.</p><p>Cập nhật nội dung trang này trong phần quản trị.</p>"),
    (2, "Về Green Store", "about-us",
     "<h1>Về Green Store</h1><p>Green Store nhận rau củ quả mỗi sáng từ nhà vườn Đà Lạt, Mộc Châu, Tây Nguyên và miền Tây, rồi giao tới bếp của bạn ngay trong ngày.</p>"),
    (3, "Điều khoản sử dụng", "terms-of-use",
     "<h1>Điều khoản sử dụng</h1><p>Nội dung mẫu. Cập nhật điều khoản của cửa hàng bạn trong phần quản trị.</p>"),
]

# ---------------------------------------------------------------------------
# Dialects
# ---------------------------------------------------------------------------
DIALECTS = {
    "postgres": {"file": "ResetToSampleData_Postgres.sql", "q": lambda n: f'"{n}"', "table": lambda t: f'"{t}"',
                 "true": "true", "false": "false", "nstr": ""},
}

DELETE_ORDER = [
    "t_vibecommerce_inventory_product_back_in_stock_subscriptions", "t_vibecommerce_cms_menu_items", "t_vibecommerce_core_entities", "t_vibecommerce_shopping_cart_cart_items",
    "t_vibecommerce_checkouts_checkout_items", "t_vibecommerce_checkouts_checkouts", "t_vibecommerce_wish_list_wish_list_items", "t_vibecommerce_wish_list_wish_lists",
    "t_vibecommerce_payments_payments", "t_vibecommerce_shipments_shipment_items", "t_vibecommerce_shipments_shipments", "t_vibecommerce_pricing_cart_rule_usages",
    "t_vibecommerce_pricing_cart_rules", "t_vibecommerce_orders_order_histories", "t_vibecommerce_orders_return_requests", "t_vibecommerce_orders_order_items", "t_vibecommerce_orders_orders", "t_vibecommerce_inventory_stock_histories",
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

    media_ids = {}
    for i, key in enumerate(sorted(CREDITS), start=1):
        media_ids[key] = i
        add("t_vibecommerce_core_media", ["Id", "Caption", "FileSize", "FileName", "MediaType"], [i, None, 0, key, 1])  # 1 = MediaType.Image

    category_media = {}
    for cid, (file, _source) in category_image_files().items():
        category_media[cid] = media_ids[file] = len(media_ids) + 1
        add("t_vibecommerce_core_media", ["Id", "Caption", "FileSize", "FileName", "MediaType"], [media_ids[file], None, 0, file, 1])

    def media(key):
        return media_ids[f"greenstore-{key}.jpg"]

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
    for (pid, name, slug, img, cats, brand, price, old, featured, origin, storage, short, desc) in PRODUCTS:
        count, total = review_stats.get(pid, (0, 0))
        rating = Raw(f"{total / count:.1f}") if count else None
        spec = (f"<table><tbody><tr><td>Xuất xứ</td><td>{origin}</td></tr>"
                f"<tr><td>Bảo quản</td><td>{storage}</td></tr></tbody></table>")
        add("t_vibecommerce_catalog_products", product_cols, [
            pid, Bool(True), name, slug, None, None, None, Bool(True), Ts(), Bool(False), ADMIN_ID, Ts(), Ts(),
            ADMIN_ID, f"<p>{short}</p>", f"<p>{desc}</p>", spec, Money(price),
            Money(old) if old else None, None, None, None, Bool(False), Bool(True), Bool(featured), Bool(False),
            Bool(True), 200, f"GS-{pid:03d}", None, name.upper(), pid, None, media(img), count, rating, brand,
            TAX_CLASS_ID])
        entity_id += 1
        add("t_vibecommerce_core_entities", ["Id", "Slug", "Name", "EntityId", "EntityTypeId"], [entity_id, slug, name, pid, "Product"])
        for cid in cats:
            pc_id += 1
            add("t_vibecommerce_catalog_product_categories", ["Id", "IsFeaturedProduct", "DisplayOrder", "CategoryId", "ProductId"],
                [pc_id, Bool(featured), 0, cid, pid])
        add("t_vibecommerce_catalog_product_media", ["Id", "ProductId", "MediaId", "DisplayOrder"], [pid, pid, media(img), 0])
        add("t_vibecommerce_catalog_product_price_histories",
            ["Id", "ProductId", "CreatedById", "CreatedOn", "Price", "OldPrice", "SpecialPrice", "SpecialPriceStart",
             "SpecialPriceEnd"],
            [pid, pid, ADMIN_ID, Ts(), Money(price), Money(old) if old else None, None, None, None])
        add("t_vibecommerce_inventory_stocks", ["Id", "ProductId", "WarehouseId", "Quantity", "ReservedQuantity"],
            [pid, pid, WAREHOUSE_ID, 200, 0])
        add("t_vibecommerce_inventory_stock_histories",
            ["Id", "ProductId", "WarehouseId", "CreatedOn", "CreatedById", "AdjustedQuantity", "Note"],
            [pid, pid, WAREHOUSE_ID, Ts(), ADMIN_ID, 200, "Nhập kho dữ liệu mẫu"])

    # Related products: each product links to the next one in the same first category.
    link_id = 0
    by_cat = {}
    for p in PRODUCTS:
        by_cat.setdefault(p[4][0], []).append(p[0])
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
    slides = [{"Image": f"greenstore-{img}.jpg", "ImageUrl": None, "Caption": cap, "SubCaption": sub,
               "LinkText": link, "TargetUrl": url} for img, cap, sub, link, url in CAROUSEL]
    widget(1, "Ưu đãi trang chủ", "CarouselWidget", 1, 0, Raw("@@JSON@@" + json_literal(slides)))
    for order, (wid, name, cat, number, order_by) in enumerate(PRODUCT_WIDGETS):
        data = {"NumberOfProducts": number, "CategoryId": cat, "OrderBy": order_by, "FeaturedOnly": False}
        widget(wid, name, "ProductWidget", 2, order, Raw("@@JSON@@" + json_literal(data)))

    for rid, (pid, rating, title, comment, reviewer) in enumerate(REVIEWS, start=1):
        add("t_vibecommerce_reviews_reviews",
            ["Id", "UserId", "Title", "Comment", "Rating", "ReviewerName", "Status", "CreatedOn", "EntityTypeId",
             "EntityId"],
            [rid, ADMIN_ID, title, comment, rating, reviewer, 5, Ts(), "Product", pid])

    return rows


INSERT_ORDER = [
    "t_vibecommerce_core_media", "t_vibecommerce_catalog_categories", "t_vibecommerce_catalog_brands", "t_vibecommerce_core_entities", "t_vibecommerce_catalog_products", "t_vibecommerce_catalog_product_categories",
    "t_vibecommerce_catalog_product_media", "t_vibecommerce_catalog_product_links", "t_vibecommerce_catalog_product_price_histories", "t_vibecommerce_inventory_stocks",
    "t_vibecommerce_inventory_stock_histories", "t_vibecommerce_cms_pages", "t_vibecommerce_cms_menu_items", "t_vibecommerce_core_widget_instances", "t_vibecommerce_core_widget_placements", "t_vibecommerce_reviews_reviews",
]


def emit(name, rows):
    d = DIALECTS[name]
    q, table = d["q"], d["table"]
    out = []

    for t in DELETE_ORDER:
        if t == "t_vibecommerce_catalog_categories":
            # Detach children first (self-referencing foreign key).
            out.append(f"UPDATE {table(t)} SET {q('ParentId')} = NULL;")
        out.append(f"DELETE FROM {table(t)};")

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
    rows = build_rows()
    OUT.mkdir(parents=True, exist_ok=True)
    for name, d in DIALECTS.items():
        (OUT / d["file"]).write_text(emit(name, rows), encoding="utf-8")

    images_out = OUT / "Images"
    if images_out.exists():
        shutil.rmtree(images_out)
    shutil.copytree(IMAGES_SRC, images_out)
    for file, source in category_image_files().values():
        shutil.copyfile(IMAGES_SRC / source, images_out / file)

    lines = ["# Green Store sample images", "",
             "All photos are from [Unsplash](https://unsplash.com) and used under the "
             "[Unsplash License](https://unsplash.com/license) (free for commercial use, no attribution required). "
             "Credits are listed as a courtesy to the photographers.", "",
             "| File | Photographer | Source |", "|---|---|---|"]
    for file, c in sorted(CREDITS.items()):
        lines.append(f"| {file} | {c['photographer']} | {c['url']} |")
    for file, source in sorted(category_image_files().values()):
        c = CREDITS[source]
        lines.append(f"| {file} (copy of {source}) | {c['photographer']} | {c['url']} |")
    (OUT / "CREDITS.md").write_text("\n".join(lines) + "\n", encoding="utf-8")
    print(f"wrote {OUT.relative_to(REPO)} ({len(PRODUCTS)} products, {len(CREDITS) + len(CATEGORY_IMAGES)} images)")


if __name__ == "__main__":
    main()
