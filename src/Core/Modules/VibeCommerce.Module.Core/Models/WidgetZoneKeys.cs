using System.Collections.Generic;

namespace VibeCommerce.Module.Core.Models;

/// <summary>
/// The standard widget zones, seeded in every store. Themes list the ones they render in their module.json
/// ("widgetZones"); the Next.js storefront renders all of them.
/// </summary>
public static class WidgetZoneKeys
{
    public const string HomeFeatured = "home-featured";
    public const string HomeMain = "home-main";
    public const string HomeAfterMain = "home-after-main";
    public const string CategoryTop = "category-top";
    public const string CategoryBottom = "category-bottom";
    public const string ProductAfterDetails = "product-after-details";
    public const string CartTop = "cart-top";
    public const string CartBottom = "cart-bottom";
    public const string CheckoutTop = "checkout-top";
    public const string CheckoutSidebar = "checkout-sidebar";
    public const string CheckoutSuccess = "checkout-success";
    public const string FooterTop = "footer-top";

    /// <summary>Zones of the home page, in page order.</summary>
    public static readonly string[] Home = [HomeFeatured, HomeMain, HomeAfterMain];

    /// <summary>
    /// Seed rows (ids 1–99 are kept for standard zones; zones declared by themes start at 1000). Names are neutral
    /// English defaults: the back office labels standard zones by key, in the admin's language.
    /// </summary>
    public static IEnumerable<WidgetZone> Standard =>
    [
        new WidgetZone(1) { Key = HomeFeatured, Page = WidgetZonePages.Home, Name = "Home page top", Description = "Right below the header: hero banner, carousel." },
        new WidgetZone(2) { Key = HomeMain, Page = WidgetZonePages.Home, Name = "Home page middle", Description = "Main content of the home page." },
        new WidgetZone(3) { Key = HomeAfterMain, Page = WidgetZonePages.Home, Name = "Home page bottom", Description = "After the main content of the home page." },
        new WidgetZone(4) { Key = CategoryTop, Page = WidgetZonePages.Category, Name = "Category page top", Description = "Above the product list of every category." },
        new WidgetZone(5) { Key = CategoryBottom, Page = WidgetZonePages.Category, Name = "Category page bottom", Description = "Below the product list of every category." },
        new WidgetZone(6) { Key = ProductAfterDetails, Page = WidgetZonePages.Product, Name = "Below product details", Description = "After the description and specifications, before related products." },
        new WidgetZone(7) { Key = CartBottom, Page = WidgetZonePages.Cart, Name = "Cart bottom", Description = "Below the cart, e.g. suggestions to add." },
        new WidgetZone(8) { Key = FooterTop, Page = WidgetZonePages.AllPages, Name = "Above the footer", Description = "Above the footer of every page." },
        new WidgetZone(9) { Key = CartTop, Page = WidgetZonePages.Cart, Name = "Top of cart", Description = "Above the cart items, e.g. a free-shipping notice." },
        new WidgetZone(10) { Key = CheckoutTop, Page = WidgetZonePages.Checkout, Name = "Checkout top", Description = "Above the delivery and payment forms, e.g. delivery times." },
        new WidgetZone(11) { Key = CheckoutSidebar, Page = WidgetZonePages.Checkout, Name = "Checkout sidebar", Description = "Below the order summary while checking out, e.g. return policy, secure payment." },
        new WidgetZone(12) { Key = CheckoutSuccess, Page = WidgetZonePages.Checkout, Name = "Order placed", Description = "Below the thank-you message after an order is placed." },
    ];

    /// <summary>First id given to zones declared by themes.</summary>
    public const long FirstThemeZoneId = 1000;
}
