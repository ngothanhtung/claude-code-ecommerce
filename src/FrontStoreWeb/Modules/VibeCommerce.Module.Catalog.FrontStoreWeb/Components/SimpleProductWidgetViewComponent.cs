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

public class SimpleProductWidgetViewComponent(IRepository<Product> productRepository,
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
        var model = new SimpleProductWidgetComponentVm
        {
            Id = widgetInstance.Id,
            WidgetName = _contentLocalizationService.GetLocalizedProperty(nameof(WidgetInstance), widgetInstance.Id, nameof(widgetInstance.Name), widgetInstance.Name),
            Setting = VibeJson.Deserialize<SimpleProductWidgetSetting>(widgetInstance.Data)
        };

        foreach (var item in model.Setting.Products)
        {
            var product = _productRepository.Query().Where(x => x.Id == item.Id).Include(x => x.ThumbnailImage).FirstOrDefault();

            if (product != null)
            {
                var productThumbnail = ProductThumbnail.FromProduct(product);
                productThumbnail.Name = _contentLocalizationService.GetLocalizedProperty(nameof(Product), productThumbnail.Id, nameof(product.Name), productThumbnail.Name);
                productThumbnail.ThumbnailUrl = _mediaService.GetThumbnailUrl(product.ThumbnailImage);
                productThumbnail.CalculatedProductPrice = _productPricingService.CalculateProductPrice(product);
                model.Products.Add(productThumbnail);
            }
        }

        return View(this.GetViewPath(), model);
    }
}
