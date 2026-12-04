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
        var query = _widgetInstanceService.GetPublished();
        if (zoneKeys is { Length: > 0 })
        {
            query = query.Where(x => zoneKeys.Contains(x.WidgetZone.Key));
        }

        var widgets = query
            .OrderBy(x => x.WidgetZoneId).ThenBy(x => x.DisplayOrder).ThenBy(x => x.Id)
            .Select(x => new StoreWidget
            {
                Id = x.Id,
                Name = x.Name,
                WidgetId = x.WidgetId,
                ViewComponentName = x.Widget.ViewComponentName,
                WidgetZoneId = x.WidgetZoneId,
                WidgetZoneKey = x.WidgetZone.Key,
                DisplayOrder = x.DisplayOrder,
                Data = x.Data,
                HtmlData = x.HtmlData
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
