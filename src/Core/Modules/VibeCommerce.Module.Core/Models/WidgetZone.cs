using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Core.Models;

/// <summary>
/// A place where widgets can be shown. Views render a zone by its <see cref="Key"/> (theme views with the
/// WidgetZone view component, headless clients with GET store/v1/widgets?zone=key). The standard zones are seeded
/// (<see cref="WidgetZoneKeys"/>); a theme may declare its own in its module.json ("widgetZones"), which the
/// storefront registers at startup. <see cref="Name"/> / <see cref="Description"/> are the neutral English defaults
/// (the back office shows translated labels for the standard zones); admins override them with
/// <see cref="CustomName"/> / <see cref="CustomDescription"/>.
/// </summary>
public class WidgetZone : EntityBase
{
    public WidgetZone(long id)
    {
        Id = id;
    }

    /// <summary>Stable identifier used by views and clients, e.g. "home-featured", "category-top".</summary>
    [Required(ErrorMessage = "The {0} field is required.")]
    [StringLength(100)]
    public string Key { get; set; }

    /// <summary>Default name (English for standard zones, as declared for theme zones). Not edited by admins.</summary>
    [Required(ErrorMessage = "The {0} field is required.")]
    [StringLength(450)]
    public string Name { get; set; }

    /// <summary>Default description, like <see cref="Name"/>.</summary>
    public string Description { get; set; }

    /// <summary>Name typed by an admin, shown as is instead of the default (null = default).</summary>
    [StringLength(450)]
    public string CustomName { get; set; }

    /// <summary>Description typed by an admin (null = default).</summary>
    public string CustomDescription { get; set; }

    /// <summary>Page the zone belongs to (<see cref="WidgetZonePages"/>), to group zones in the back office.</summary>
    [StringLength(50)]
    public string Page { get; set; }

    /// <summary>
    /// Names of the installed themes whose views render this zone, comma-separated. Written by the storefront at
    /// startup from the themes' module.json "widgetZones" (the back office never loads themes).
    /// </summary>
    public string Themes { get; set; }
}

/// <summary>Pages that have widget zones.</summary>
public static class WidgetZonePages
{
    public const string Home = "Home";
    public const string Category = "Category";
    public const string Product = "Product";
    public const string Cart = "Cart";
    public const string Checkout = "Checkout";
    public const string AllPages = "AllPages";
}
