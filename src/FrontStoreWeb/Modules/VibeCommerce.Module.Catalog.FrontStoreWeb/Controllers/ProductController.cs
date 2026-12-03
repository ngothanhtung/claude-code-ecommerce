using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Module.Catalog.FrontStore.Services;
using VibeCommerce.Module.Catalog.FrontStore.ViewModels;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Core.Events;

namespace VibeCommerce.Module.Catalog.FrontStoreWeb.Controllers;

[Area("Catalog")]
[ApiExplorerSettings(IgnoreApi = true)]
public class ProductController(IStoreCatalogService storeCatalogService, IRepository<Product> productRepository, IDomainEventPublisher events) : Controller
{
    private readonly IStoreCatalogService _storeCatalogService = storeCatalogService;
    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IDomainEventPublisher _events = events;

    public async Task<IActionResult> ProductDetail(long id)
    {
        var model = _storeCatalogService.GetProductDetail(id);
        if (model == null)
        {
            return NotFound();
        }

        await _events.Publish(new EntityViewed { EntityId = model.Id, EntityTypeId = "Product" });
        _productRepository.SaveChanges();
        return View(model);
    }
}
