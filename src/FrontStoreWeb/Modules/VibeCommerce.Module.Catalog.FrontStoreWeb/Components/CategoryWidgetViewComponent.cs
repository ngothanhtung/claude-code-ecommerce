using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Catalog.FrontStore.Services;
using VibeCommerce.Module.Catalog.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Catalog.ViewModels;
using VibeCommerce.Module.Core.FrontStoreWeb.ViewModels;

namespace VibeCommerce.Module.Catalog.FrontStoreWeb.Components;

public class CategoryWidgetViewComponent(IStoreWidgetCatalogService widgetCatalogService) : ViewComponent
{
    private readonly IStoreWidgetCatalogService _widgetCatalogService = widgetCatalogService;

    public IViewComponentResult Invoke(WidgetInstanceViewModel widgetInstance)
    {
        var model = new CategoryWidgetComponentVm
        {
            Id = widgetInstance.Id,
            WidgetName = widgetInstance.Name
        };
        var settings = VibeJson.Deserialize<CategoryWidgetSettings>(widgetInstance.Data);
        var category = settings == null ? null : _widgetCatalogService.GetCategory(settings.CategoryId);
        if (category != null)
        {
            model.Category = new CategoryThumbnail
            {
                Id = category.Id,
                Name = category.Name,
                Slug = category.Slug,
                Description = category.Description,
                ThumbnailUrl = category.ThumbnailUrl
            };
        }

        return View(this.GetViewPath(), model);
    }
}
