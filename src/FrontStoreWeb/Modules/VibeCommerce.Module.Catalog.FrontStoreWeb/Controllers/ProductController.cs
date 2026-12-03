using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Core.Events;
using VibeCommerce.Module.Catalog.FrontStore.Services;
using VibeCommerce.Module.Catalog.FrontStore.ViewModels;

namespace VibeCommerce.Module.Catalog.FrontStoreWeb.Controllers
{
    [Area("Catalog")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public class ProductController : Controller
    {
        private readonly IStoreCatalogService _storeCatalogService;
        private readonly IRepository<Product> _productRepository;
        private readonly IDomainEventPublisher _events;

        public ProductController(IStoreCatalogService storeCatalogService, IRepository<Product> productRepository, IDomainEventPublisher events)
        {
            _storeCatalogService = storeCatalogService;
            _productRepository = productRepository;
            _events = events;
        }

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
}
