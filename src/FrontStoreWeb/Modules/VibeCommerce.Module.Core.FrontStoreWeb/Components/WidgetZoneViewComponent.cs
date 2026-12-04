using System.Linq;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Core.FrontStore.Services;
using VibeCommerce.Module.Core.FrontStoreWeb.ViewModels;

namespace VibeCommerce.Module.Core.FrontStoreWeb.Components;

/// <summary>
/// Renders the published widgets of one widget zone, wherever a view puts it:
/// <c>@await Component.InvokeAsync("WidgetZone", new { key = "category-top" })</c>. A theme lists the zones its
/// views render in its module.json ("widgetZones"), so the back office knows them. Renders nothing when the zone
/// is empty; <paramref name="containerClass"/> wraps the widgets (e.g. a full-width spot outside the page container).
/// </summary>
public class WidgetZoneViewComponent(IStoreWidgetService storeWidgetService) : ViewComponent
{
    private readonly IStoreWidgetService _storeWidgetService = storeWidgetService;

    public IViewComponentResult Invoke(string key, string containerClass = null)
    {
        var widgets = _storeWidgetService.GetPublishedWidgets(key).Select(x => x.ToViewModel()).ToList();
        if (widgets.Count == 0)
        {
            return Content(string.Empty);
        }

        ViewData["ContainerClass"] = containerClass;
        ViewData["ZoneKey"] = key;
        return View(this.GetViewPath(), widgets);
    }
}
