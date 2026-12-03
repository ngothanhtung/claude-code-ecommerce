using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Cms.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Cms.ViewModels;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Core.FrontStoreWeb.ViewModels;

namespace VibeCommerce.Module.Cms.FrontStoreWeb.Components;

/// <summary>Home page banner managed in the back office; the theme's home view hides its built-in hero when one is published.</summary>
public class HeroWidgetViewComponent(IMediaService mediaService, IStringLocalizerFactory stringLocalizerFactory) : ViewComponent
{
    private readonly IMediaService _mediaService = mediaService;
    private readonly IStringLocalizer _localizer = stringLocalizerFactory.Create(null);

    public IViewComponentResult Invoke(WidgetInstanceViewModel widgetInstance)
    {
        ArgumentNullException.ThrowIfNull(widgetInstance);

        var setting = VibeJson.Deserialize<HeroWidgetSetting>(widgetInstance.Data) ?? new HeroWidgetSetting();
        var model = new HeroWidgetViewComponentVm
        {
            Id = widgetInstance.Id,
            Kicker = Translate(setting.Kicker),
            Title = Translate(setting.Title),
            Description = Translate(setting.Description),
            ImageUrl = string.IsNullOrEmpty(setting.Image) ? null : _mediaService.GetMediaUrl(setting.Image),
            Buttons = [.. (setting.Buttons ?? []).Select(x => new HeroWidgetButton { Text = Translate(x.Text), Url = x.Url })]
        };

        return View(this.GetViewPath(), model);
    }

    private string Translate(string text) => string.IsNullOrWhiteSpace(text) ? text : _localizer.GetString(text);
}
