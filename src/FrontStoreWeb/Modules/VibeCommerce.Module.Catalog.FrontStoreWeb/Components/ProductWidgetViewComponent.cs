using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Catalog.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Catalog.ViewModels;
using VibeCommerce.Module.Core.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Core.ViewModels;

namespace VibeCommerce.Module.Catalog.FrontStoreWeb.Components;

public class ProductWidgetViewComponent(IRepository<Product> productRepository,
    IMediaService mediaService,
    IProductPricingService productPricingService,
    IContentLocalizationService contentLocalizationService) : ViewComponent
{
    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IMediaService _mediaService = mediaService;
    private readonly IProductPricingService _productPricingService = productPricingService;
    private readonly IContentLocalizationService _contentLocalizationService = contentLocalizationService;

    public IViewComponentResult Invoke(WidgetInstanceViewModel widgetInstance)
    {
        var model = new ProductWidgetComponentVm
        {
            Id = widgetInstance.Id,
            WidgetName = _contentLocalizationService.GetLocalizedProperty(nameof(WidgetInstance), widgetInstance.Id, nameof(widgetInstance.Name), widgetInstance.Name),
            Setting = VibeJson.Deserialize<ProductWidgetSetting>(widgetInstance.Data)
        };

        var query = _productRepository.Query()
          .Where(x => x.IsPublished && x.IsVisibleIndividually);

        if (model.Setting.CategoryId.HasValue && model.Setting.CategoryId.Value > 0)
        {
            query = query.Where(x => x.Categories.Any(c => c.CategoryId == model.Setting.CategoryId.Value));
        }

        if (model.Setting.FeaturedOnly)
        {
            query = query.Where(x => x.IsFeatured);
        }

        model.Products = [.. query
          .Include(x => x.ThumbnailImage)
          .OrderByDescending(x => x.CreatedOn)
          .Take(model.Setting.NumberOfProducts)
          .Select(x => ProductThumbnail.FromProduct(x))];

        foreach (var product in model.Products)
        {
            product.Name = _contentLocalizationService.GetLocalizedProperty(nameof(Product), product.Id, nameof(product.Name), product.Name);
            product.ThumbnailUrl = _mediaService.GetThumbnailUrl(product.ThumbnailImage);
            product.CalculatedProductPrice = _productPricingService.CalculateProductPrice(product);
        }

        return View(this.GetViewPath(), model);
    }
}
