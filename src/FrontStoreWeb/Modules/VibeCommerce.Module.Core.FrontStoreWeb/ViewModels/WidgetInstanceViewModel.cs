using VibeCommerce.Module.Core.ViewModels;
namespace VibeCommerce.Module.Core.FrontStoreWeb.ViewModels;

public class WidgetInstanceViewModel
{
    public long Id { get; set; }

    public string Name { get; set; }

    public string ViewComponentName { get; set; }

    public long WidgetZoneId { get; set; }

    /// <summary>Key of the zone, e.g. "home-featured" (WidgetZoneKeys).</summary>
    public string WidgetZoneKey { get; set; }

    public string Data { get; set; }

    public string HtmlData { get; set; }

    public string WidgetId { get; set; }
}

public static class WidgetInstanceViewModelExtensions
{
    public static WidgetInstanceViewModel ToViewModel(this VibeCommerce.Module.Core.FrontStore.Services.StoreWidget widget) => new()
    {
        Id = widget.Id,
        Name = widget.Name,
        ViewComponentName = widget.ViewComponentName,
        WidgetId = widget.WidgetId,
        WidgetZoneId = widget.WidgetZoneId,
        WidgetZoneKey = widget.WidgetZoneKey,
        Data = widget.Data,
        HtmlData = widget.HtmlData
    };
}
