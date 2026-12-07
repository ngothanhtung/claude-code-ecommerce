using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.FrontStoreWeb.ViewModels;

namespace VibeCommerce.Module.Vendors.FrontStoreWeb.Controllers;

/// <summary>The vendor portal of the theme storefront (/vendor).</summary>
public static class VendorPortal
{
    public static readonly PortalInfo Info = new()
    {
        Audience = AccountAudiences.Vendor,
        NameKey = "Seller portal",
        Icon = /*lucide*/ "store",
        HomePath = "/vendor",
        Nav =
        [
            new PortalNavItem("Overview", "/vendor", /*lucide*/ "layout-dashboard"),
            new PortalNavItem("Orders", "/vendor/orders", /*lucide*/ "shopping-bag"),
            new PortalNavItem("Products", "/vendor/products", /*lucide*/ "package"),
            new PortalNavItem("Stock", "/vendor/stock", /*lucide*/ "warehouse"),
            new PortalNavItem("Shipments", "/vendor/shipments", /*lucide*/ "truck")
        ]
    };
}
