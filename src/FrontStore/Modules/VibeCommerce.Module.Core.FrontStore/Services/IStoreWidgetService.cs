using System.Collections.Generic;

namespace VibeCommerce.Module.Core.FrontStore.Services;

/// <summary>
/// Widget instances shown on the storefront home page (zones HomeFeatured / HomeMainContent /
/// HomeAfterMainContent), shared by the theme shop and the headless API.
/// </summary>
public interface IStoreWidgetService
{
    /// <summary>Published widgets (PublishStart in the past, PublishEnd not reached), by zone then DisplayOrder; name and HTML translated.</summary>
    IList<StoreWidget> GetPublishedWidgets(long? zoneId = null);
}

public class StoreWidget
{
    public long Id { get; set; }

    public string Name { get; set; }

    /// <summary>Widget type, e.g. CarouselWidget, ProductWidget, HtmlWidget.</summary>
    public string WidgetId { get; set; }

    public string ViewComponentName { get; set; }

    public long WidgetZoneId { get; set; }

    public int DisplayOrder { get; set; }

    /// <summary>Settings of the widget type as JSON (VibeJson.Default shape).</summary>
    public string Data { get; set; }

    public string HtmlData { get; set; }
}
