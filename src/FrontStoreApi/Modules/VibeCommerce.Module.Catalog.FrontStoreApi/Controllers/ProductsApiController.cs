using System;
using System.Linq;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.FrontStoreApi.ViewModels;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Core.Events;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStoreApi.Controllers;
using VibeCommerce.Module.Catalog.FrontStore.Services;

namespace VibeCommerce.Module.Catalog.FrontStoreApi.Controllers
{
    [Route(Prefix + "/products")]
    public class ProductsApiController : StoreApiControllerBase
    {
        private readonly IStoreCatalogService _storeCatalogService;
        private readonly IRepository<Product> _productRepository;
        private readonly IDomainEventPublisher _events;

        public ProductsApiController(IStoreCatalogService storeCatalogService, IRepository<Product> productRepository, IDomainEventPublisher events)
        {
            _storeCatalogService = storeCatalogService;
            _productRepository = productRepository;
            _events = events;
        }

        /// <summary>
        /// Published products, optionally in a category, of a brand or matching a search, narrowed by price and
        /// by category / brand slugs (comma-separated). Sort: price-asc (default), price-desc, name, newest.
        /// </summary>
        [HttpGet]
        public ActionResult<ProductListDto> List(
            [FromQuery] long? category,
            [FromQuery] long? brand,
            [FromQuery] string q,
            [FromQuery] decimal? minPrice,
            [FromQuery] decimal? maxPrice,
            [FromQuery] string categories,
            [FromQuery] string brands,
            [FromQuery] string sort,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] bool facets = false)
        {
            var result = _storeCatalogService.ListProducts(new StoreProductQuery
            {
                CategoryId = category,
                BrandId = brand,
                Search = q,
                MinPrice = minPrice,
                MaxPrice = maxPrice,
                CategorySlugs = Split(categories),
                BrandSlugs = Split(brands),
                Sort = sort,
                Page = page,
                PageSize = pageSize,
                IncludeFilters = facets
            });

            return new ProductListDto
            {
                Total = result.Total,
                Page = result.Page,
                PageSize = result.PageSize,
                Items = result.Products.Select(p => CatalogApiMapper.Summary(p, AbsoluteUrl)).ToList(),
                Facets = !facets ? null : new ProductFacetsDto
                {
                    MinPrice = result.Filters.Price.MinPrice,
                    MaxPrice = result.Filters.Price.MaxPrice,
                    Categories = result.Filters.Categories.Select(c => new FacetDto { Id = c.Id, Name = c.Name, Slug = c.Slug, ParentId = c.ParentId, Count = c.Count }).ToList(),
                    Brands = result.Filters.Brands.Select(b => new FacetDto { Id = b.Id, Name = b.Name, Slug = b.Slug, Count = b.Count }).ToList()
                }
            };
        }

        /// <summary>A published product with options, variations, images and related products.</summary>
        [HttpGet("{id:long}")]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ProductDetailDto>> Get(long id)
        {
            var product = _storeCatalogService.GetProductDetail(id);
            if (product == null)
            {
                return NotFound();
            }

            // Recently viewed / activity log need a shopper; never create a guest account just for a page view.
            if (User.Identity?.IsAuthenticated == true || Request.Headers.ContainsKey(WorkContext.GuestTokenHeader))
            {
                await _events.Publish(new EntityViewed { EntityId = product.Id, EntityTypeId = "Product" });
                _productRepository.SaveChanges();
            }

            return CatalogApiMapper.Detail(product, AbsoluteUrl);
        }

        private static string[] Split(string value) =>
            string.IsNullOrWhiteSpace(value) ? Array.Empty<string>() : value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
