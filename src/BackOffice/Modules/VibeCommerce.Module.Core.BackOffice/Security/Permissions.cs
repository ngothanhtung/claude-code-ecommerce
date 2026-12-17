using System.Collections.Generic;
using VibeCommerce.Infrastructure.Security;

namespace VibeCommerce.Module.Core.BackOffice.Security;

/// <summary>
/// The standard back-office permissions. Areas holding customer or money data have <c>.view</c> + <c>.manage</c>
/// (<c>.manage</c> implies <c>.view</c>); reference data every screen needs (catalog, tax classes, warehouses,
/// locations…) can be read by any staff member, so those areas only have <c>.manage</c>.
/// </summary>
public static class Permissions
{
    public const string DashboardView = "dashboard.view";

    public const string OrdersView = "orders.view";
    public const string OrdersManage = "orders.manage";

    public const string ShipmentsView = "shipments.view";
    public const string ShipmentsManage = "shipments.manage";

    /// <summary>The store's own delivery people (shipper portal accounts).</summary>
    public const string ShippersView = "shippers.view";
    public const string ShippersManage = "shippers.manage";

    public const string ReturnsView = "returns.view";
    public const string ReturnsManage = "returns.manage";

    public const string GiftCardsView = "gift-cards.view";
    public const string GiftCardsManage = "gift-cards.manage";

    public const string CustomersView = "customers.view";
    public const string CustomersManage = "customers.manage";

    /// <summary>Sellers of the marketplace and their seller portal accounts.</summary>
    public const string VendorsView = "vendors.view";
    public const string VendorsManage = "vendors.manage";

    public const string RewardPointsManage = "reward-points.manage";

    public const string AffiliatesView = "affiliates.view";
    public const string AffiliatesManage = "affiliates.manage";
    public const string AffiliatesPayouts = "affiliates.payouts";

    public const string DiscountsView = "discounts.view";
    public const string DiscountsManage = "discounts.manage";

    public const string ProductsManage = "catalog.products.manage";
    public const string CategoriesManage = "catalog.categories.manage";
    public const string AttributesManage = "catalog.attributes.manage";

    public const string InventoryView = "inventory.view";
    public const string InventoryManage = "inventory.manage";
    public const string InventoryApprove = "inventory.approve";
    public const string InventoryCost = "inventory.cost";

    public const string PagesManage = "cms.pages.manage";
    public const string WidgetsManage = "cms.widgets.manage";
    public const string NewsManage = "news.manage";

    /// <summary>Rename and delete images of the editors' image library (browsing and uploading is open to every staff member who edits rich text).</summary>
    public const string MediaManage = "media.manage";

    public const string ReviewsView = "reviews.view";
    public const string ReviewsManage = "reviews.manage";

    public const string ContactsView = "contacts.view";
    public const string ContactsManage = "contacts.manage";

    public const string LocalizationManage = "localization.manage";

    public const string StoreSettingsManage = "settings.store.manage";
    public const string SystemSettingsManage = "settings.system.manage";
    public const string SampleData = "settings.sample-data";

    public const string StaffView = "staff.view";
    public const string StaffManage = "staff.manage";

    public const string AuditLogView = "audit-log.view";
}

/// <summary>Labels and groups of <see cref="Permissions"/> for the role editor (Vietnamese keys; the admin app translates them).</summary>
public class StandardPermissionProvider : IPermissionProvider
{
    public IEnumerable<PermissionDefinition> Permissions { get; } =
    [
        new(Security.Permissions.DashboardView, "Tổng quan", "Xem bảng điều khiển doanh số"),

        new(Security.Permissions.OrdersView, "Đơn hàng", "Xem đơn hàng, hoá đơn và xuất danh sách"),
        new(Security.Permissions.OrdersManage, "Đơn hàng", "Tạo đơn, đổi trạng thái, sửa đơn hàng"),
        new(Security.Permissions.ShipmentsView, "Đơn hàng", "Xem vận đơn"),
        new(Security.Permissions.ShipmentsManage, "Đơn hàng", "Tạo và cập nhật vận đơn"),
        new(Security.Permissions.ShippersView, "Đơn hàng", "Xem người giao hàng"),
        new(Security.Permissions.ShippersManage, "Đơn hàng", "Thêm, sửa tài khoản người giao hàng"),
        new(Security.Permissions.ReturnsView, "Đơn hàng", "Xem yêu cầu trả hàng"),
        new(Security.Permissions.ReturnsManage, "Đơn hàng", "Xử lý yêu cầu trả hàng, sửa lý do và hướng xử lý"),
        new(Security.Permissions.GiftCardsView, "Đơn hàng", "Xem thẻ quà tặng"),
        new(Security.Permissions.GiftCardsManage, "Đơn hàng", "Tạo, sửa thẻ quà tặng và cài đặt"),

        new(Security.Permissions.CustomersView, "Khách hàng", "Xem khách hàng và nhóm khách hàng"),
        new(Security.Permissions.CustomersManage, "Khách hàng", "Thêm, sửa, xoá khách hàng và nhóm khách hàng"),
        new(Security.Permissions.RewardPointsManage, "Khách hàng", "Cộng / trừ điểm thưởng và cài đặt điểm thưởng"),

        new(Security.Permissions.VendorsView, "Người bán", "Xem người bán và tài khoản của họ"),
        new(Security.Permissions.VendorsManage, "Người bán", "Thêm, sửa người bán và tài khoản cổng người bán"),

        new(Security.Permissions.AffiliatesView, "Cộng tác viên", "Xem cộng tác viên, hoa hồng và chi trả"),
        new(Security.Permissions.AffiliatesManage, "Cộng tác viên", "Duyệt, sửa cộng tác viên, hạng, quy tắc hoa hồng và cài đặt"),
        new(Security.Permissions.AffiliatesPayouts, "Cộng tác viên", "Tạo và xử lý chi trả hoa hồng"),

        new(Security.Permissions.DiscountsView, "Khuyến mãi", "Xem giảm giá và lượt dùng"),
        new(Security.Permissions.DiscountsManage, "Khuyến mãi", "Tạo, sửa giảm giá và gán cho sản phẩm"),

        new(Security.Permissions.ProductsManage, "Hàng hoá", "Thêm, sửa, xoá sản phẩm, giá và bản dịch"),
        new(Security.Permissions.CategoriesManage, "Hàng hoá", "Sửa danh mục và thương hiệu"),
        new(Security.Permissions.AttributesManage, "Hàng hoá", "Sửa thuộc tính, tuỳ chọn và mẫu sản phẩm"),
        new(Security.Permissions.InventoryView, "Kho hàng", "Xem tồn kho, sổ kho, phiếu kho, kiểm kê và báo cáo"),
        new(Security.Permissions.InventoryManage, "Kho hàng", "Lập phiếu nhập / xuất / chuyển kho, kiểm kê, sửa kho, nhà cung cấp và combo"),
        new(Security.Permissions.InventoryApprove, "Kho hàng", "Duyệt và ghi sổ phiếu kho, kiểm kê; điều chỉnh tồn nhanh; huỷ phiếu đã ghi sổ"),
        new(Security.Permissions.InventoryCost, "Kho hàng", "Xem giá vốn, giá trị tồn kho và giá vốn hàng bán"),

        new(Security.Permissions.PagesManage, "Nội dung", "Sửa trang nội dung, chuyên mục trang và menu"),
        new(Security.Permissions.WidgetsManage, "Nội dung", "Sửa widget, vị trí và nhóm widget"),
        new(Security.Permissions.NewsManage, "Nội dung", "Viết và sửa tin tức"),
        new(Security.Permissions.MediaManage, "Nội dung", "Sửa thông tin, tạo bản thu nhỏ và xoá ảnh trong thư viện ảnh"),
        new(Security.Permissions.ReviewsView, "Nội dung", "Xem đánh giá và bình luận"),
        new(Security.Permissions.ReviewsManage, "Nội dung", "Duyệt, trả lời đánh giá và bình luận"),
        new(Security.Permissions.ContactsView, "Nội dung", "Xem liên hệ của khách"),
        new(Security.Permissions.ContactsManage, "Nội dung", "Xử lý liên hệ, sửa chủ đề liên hệ"),

        new(Security.Permissions.LocalizationManage, "Hệ thống", "Ngôn ngữ, dịch giao diện và bản dịch nội dung"),
        new(Security.Permissions.StoreSettingsManage, "Hệ thống", "Giao diện, thanh toán, vận chuyển, thuế và quốc gia"),
        new(Security.Permissions.SystemSettingsManage, "Hệ thống", "Cài đặt chung của hệ thống"),
        new(Security.Permissions.SampleData, "Hệ thống", "Nạp lại dữ liệu mẫu (xoá dữ liệu bán hàng)"),
        new(Security.Permissions.StaffView, "Hệ thống", "Xem nhân sự và vai trò"),
        new(Security.Permissions.StaffManage, "Hệ thống", "Thêm, sửa nhân sự và phân quyền"),
        new(Security.Permissions.AuditLogView, "Hệ thống", "Xem nhật ký thao tác")
    ];
}
