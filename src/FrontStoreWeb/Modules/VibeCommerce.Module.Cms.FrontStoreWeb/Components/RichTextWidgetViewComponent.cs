using System;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Cms.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Cms.ViewModels;
using VibeCommerce.Module.Core.FrontStoreWeb.ViewModels;

namespace VibeCommerce.Module.Cms.FrontStoreWeb.Components;

/// <summary>Free content from the back office's rich text editor ("Nội dung tự do"), styled with the theme's text styles.</summary>
public class RichTextWidgetViewComponent : ViewComponent
{
    public IViewComponentResult Invoke(WidgetInstanceViewModel widgetInstance)
    {
        ArgumentNullException.ThrowIfNull(widgetInstance);
        if (string.IsNullOrWhiteSpace(widgetInstance.HtmlData))
        {
            return Content(string.Empty);
        }

        var setting = VibeJson.Deserialize<RichTextWidgetSetting>(widgetInstance.Data) ?? new RichTextWidgetSetting();
        var model = new RichTextWidgetViewComponentVm
        {
            Id = widgetInstance.Id,
            Title = setting.ShowTitle ? widgetInstance.Name : null,
            Html = widgetInstance.HtmlData,
            Wide = setting.Width == RichTextWidths.Wide,
            Centered = setting.Align == "center",
            Highlight = setting.Highlight
        };

        return View(this.GetViewPath(), model);
    }
}
