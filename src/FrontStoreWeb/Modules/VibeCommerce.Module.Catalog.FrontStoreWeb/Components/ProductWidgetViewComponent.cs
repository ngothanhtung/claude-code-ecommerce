using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Catalog.FrontStore.Services;
using VibeCommerce.Module.Catalog.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Catalog.ViewModels;
using VibeCommerce.Module.Core.FrontStoreWeb.ViewModels;

namespace VibeCommerce.Module.Catalog.FrontStoreWeb.Components;

public class ProductWidgetViewComponent(IStoreWidgetCatalogService widgetCatalogService) : ViewComponent
{
    private readonly IStoreWidgetCatalogService _widgetCatalogService = widgetCatalogService;

    public IViewComponentResult Invoke(WidgetInstanceViewModel widgetInstance)
    {
        var setting = VibeJson.Deserialize<ProductWidgetSetting>(widgetInstance.Data) ?? new ProductWidgetSetting();
        var model = new ProductWidgetComponentVm
        {
            Id = widgetInstance.Id,
            WidgetName = widgetInstance.Name,
            Setting = setting,
            Products = _widgetCatalogService.GetWidgetProducts(setting)
        };

        return View(this.GetViewPath(), model);
    }
}
