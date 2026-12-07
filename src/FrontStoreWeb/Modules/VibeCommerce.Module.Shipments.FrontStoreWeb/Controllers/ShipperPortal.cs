using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.FrontStoreWeb.ViewModels;

namespace VibeCommerce.Module.Shipments.FrontStoreWeb.Controllers;

/// <summary>The shipper portal of the theme storefront (/shipper).</summary>
public static class ShipperPortal
{
    public static readonly PortalInfo Info = new()
    {
        Audience = AccountAudiences.Shipper,
        NameKey = "Shipper portal",
        Icon = /*lucide*/ "bike",
        HomePath = "/shipper",
        Nav = [new PortalNavItem("My deliveries", "/shipper", /*lucide*/ "package")]
    };
}
