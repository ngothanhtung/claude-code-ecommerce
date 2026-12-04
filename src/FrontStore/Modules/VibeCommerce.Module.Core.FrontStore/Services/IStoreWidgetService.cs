using System.Collections.Generic;

namespace VibeCommerce.Module.Core.FrontStore.Services;

/// <summary>
/// Widget instances shown on the storefront, by widget zone (WidgetZoneKeys: home-featured, category-top,
/// footer-top…), shared by the theme shop and the headless API.
/// </summary>
public interface IStoreWidgetService
{
    /// <summary>
    /// Published widgets (PublishStart in the past, PublishEnd not reached) of the given zone keys, or of every zone
    /// when none is given; by zone then DisplayOrder; name and HTML translated. One entry per placement: a widget
    /// placed in several zones comes back once for each (same <see cref="StoreWidget.Id"/>).
    /// </summary>
    IList<StoreWidget> GetPublishedWidgets(params string[] zoneKeys);
}

/// <summary>A published widget in one zone (a placement).</summary>
public class StoreWidget
{
    public long Id { get; set; }

    public string Name { get; set; }

    /// <summary>Widget type, e.g. CarouselWidget, ProductWidget, HtmlWidget.</summary>
    public string WidgetId { get; set; }

    public string ViewComponentName { get; set; }

    public long WidgetZoneId { get; set; }

    /// <summary>Key of the zone, e.g. "home-featured".</summary>
    public string WidgetZoneKey { get; set; }

    /// <summary>Order within <see cref="WidgetZoneKey"/>.</summary>
    public int DisplayOrder { get; set; }

    /// <summary>Settings of the widget type as JSON (VibeJson.Default shape).</summary>
    public string Data { get; set; }

    public string HtmlData { get; set; }
}
