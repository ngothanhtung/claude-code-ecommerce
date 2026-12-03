using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Catalog.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.ViewModels;
using VibeCommerce.Module.Core.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Core.ViewModels;

namespace VibeCommerce.Module.Catalog.FrontStoreWeb.Components;

public class CategoryWidgetViewComponent(IRepository<Category> categoriesRepository, IMediaService mediaService, IContentLocalizationService contentLocalizationService) : ViewComponent
{
    private readonly IRepository<Category> _categoriesRepository = categoriesRepository;
    private readonly IMediaService _mediaService = mediaService;
    private readonly IContentLocalizationService _contentLocalizationService = contentLocalizationService;

    public IViewComponentResult Invoke(WidgetInstanceViewModel widgetInstance)
    {
        var model = new CategoryWidgetComponentVm() {
            Id = widgetInstance.Id,
            WidgetName = _contentLocalizationService.GetLocalizedProperty(nameof(WidgetInstance), widgetInstance.Id, nameof(widgetInstance.Name), widgetInstance.Name),
        };
        var settings = VibeJson.Deserialize<CategoryWidgetSettings>(widgetInstance.Data);
        if (settings != null)
        {
            var category = _categoriesRepository.Query()
                .Include(c => c.ThumbnailImage)
                .FirstOrDefault(c => c.Id == settings.CategoryId);
            model.Category = new CategoryThumbnail() {
                Id = category.Id,
                Description = category.Description,
                Name = category.Name,
                Slug = category.Slug,
                ThumbnailImage = category.ThumbnailImage,
                ThumbnailUrl = _mediaService.GetThumbnailUrl(category.ThumbnailImage)
            };
        }

        return View(this.GetViewPath(), model);
    }
}
