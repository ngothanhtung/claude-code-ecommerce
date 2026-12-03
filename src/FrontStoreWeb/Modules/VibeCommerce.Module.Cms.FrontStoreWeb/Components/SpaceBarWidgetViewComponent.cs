using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Cms.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Cms.ViewModels;
using VibeCommerce.Module.Core.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Core.ViewModels;

namespace VibeCommerce.Module.Cms.FrontStoreWeb.Components;

public class SpaceBarWidgetViewComponent(IMediaService mediaService, IStringLocalizerFactory stringLocalizerFactory, IContentLocalizationService contentLocalizationService) : ViewComponent
{
    private readonly IMediaService _mediaService = mediaService;
    private readonly IStringLocalizer _localizer = stringLocalizerFactory.Create(null);
    private readonly IContentLocalizationService _contentLocalizationService = contentLocalizationService;

    public IViewComponentResult Invoke(WidgetInstanceViewModel widgetInstance)
    {
        var model = new SpaceBarWidgetComponentVm
        {
            Id = widgetInstance.Id,
            WidgetName = _contentLocalizationService.GetLocalizedProperty(nameof(WidgetInstance), widgetInstance.Id, nameof(widgetInstance.Name), widgetInstance.Name),
            Items = VibeJson.Deserialize<List<SpaceBarWidgetSetting>>(widgetInstance.Data)
        };

        foreach (var item in model.Items)
        {
            if (!string.IsNullOrWhiteSpace(item.Title)) { item.Title = _localizer[item.Title]; }
            if (!string.IsNullOrWhiteSpace(item.Description)) { item.Description = _localizer[item.Description]; }

            if (!string.IsNullOrEmpty(item.Image))
            {
                item.ImageUrl = _mediaService.GetMediaUrl(item.Image);
            }
        }

        return View(this.GetViewPath(), model);
    }
}
