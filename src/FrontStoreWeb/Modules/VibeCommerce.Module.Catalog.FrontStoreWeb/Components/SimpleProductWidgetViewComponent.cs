using System.Linq;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Catalog.FrontStore.Services;
using VibeCommerce.Module.Catalog.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Catalog.ViewModels;
using VibeCommerce.Module.Core.FrontStoreWeb.ViewModels;

namespace VibeCommerce.Module.Catalog.FrontStoreWeb.Components;

public class SimpleProductWidgetViewComponent(IStoreWidgetCatalogService widgetCatalogService) : ViewComponent
{
    private readonly IStoreWidgetCatalogService _widgetCatalogService = widgetCatalogService;

    public IViewComponentResult Invoke(WidgetInstanceViewModel widgetInstance)
    {
        var setting = VibeJson.Deserialize<SimpleProductWidgetSetting>(widgetInstance.Data) ?? new SimpleProductWidgetSetting();
        var model = new SimpleProductWidgetComponentVm
        {
            Id = widgetInstance.Id,
            WidgetName = widgetInstance.Name,
            Setting = setting
        };
        foreach (var product in _widgetCatalogService.GetProducts(setting.Products.Select(x => x.Id)))
        {
            model.Products.Add(product);
        }

        return View(this.GetViewPath(), model);
    }
}
