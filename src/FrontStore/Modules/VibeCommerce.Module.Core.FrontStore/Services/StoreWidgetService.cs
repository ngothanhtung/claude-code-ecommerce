using System.Collections.Generic;
using System.Linq;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Core.FrontStore.Services;

public class StoreWidgetService(IWidgetInstanceService widgetInstanceService, IContentLocalizationService contentLocalizationService) : IStoreWidgetService
{
    private readonly IWidgetInstanceService _widgetInstanceService = widgetInstanceService;
    private readonly IContentLocalizationService _contentLocalizationService = contentLocalizationService;

    public IList<StoreWidget> GetPublishedWidgets(params string[] zoneKeys)
    {
        // One entry per placement: a widget placed in two zones comes back once for each.
        var placements = _widgetInstanceService.GetPublished().SelectMany(x => x.Placements);
        if (zoneKeys is { Length: > 0 })
        {
            placements = placements.Where(x => zoneKeys.Contains(x.WidgetZone.Key));
        }

        var widgets = placements
            .OrderBy(x => x.WidgetZoneId).ThenBy(x => x.DisplayOrder).ThenBy(x => x.WidgetInstanceId)
            .Select(x => new StoreWidget
            {
                Id = x.WidgetInstanceId,
                Name = x.WidgetInstance.Name,
                WidgetId = x.WidgetInstance.WidgetId,
                ViewComponentName = x.WidgetInstance.Widget.ViewComponentName,
                WidgetZoneId = x.WidgetZoneId,
                WidgetZoneKey = x.WidgetZone.Key,
                DisplayOrder = x.DisplayOrder,
                Data = x.WidgetInstance.Data,
                HtmlData = x.WidgetInstance.HtmlData
            })
            .ToList();

        var translate = _contentLocalizationService.GetLocalizationFunction<WidgetInstance>();
        foreach (var widget in widgets)
        {
            widget.Name = translate(widget.Id, nameof(widget.Name), widget.Name);
            widget.HtmlData = translate(widget.Id, nameof(widget.HtmlData), widget.HtmlData);
        }

        return widgets;
    }
}
