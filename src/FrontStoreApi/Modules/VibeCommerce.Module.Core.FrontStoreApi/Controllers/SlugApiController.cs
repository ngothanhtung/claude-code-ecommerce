using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.FrontStoreApi.Controllers
{
    /// <summary>
    /// Resolves a storefront URL slug ("ao-thun-cotton") to what it shows, so a headless client can route
    /// /{slug} the way the storefront does: { entityType: "Product" | "Category" | "Brand" | "Page" | "NewsItem" | …, entityId }.
    /// </summary>
    [Route(Prefix + "/slugs")]
    public class SlugApiController : StoreApiControllerBase
    {
        private readonly IRepository<Entity> _entityRepository;

        public SlugApiController(IRepository<Entity> entityRepository)
        {
            _entityRepository = entityRepository;
        }

        [HttpGet("{slug}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Get(string slug)
        {
            var entity = await _entityRepository.Query()
                .Where(x => x.Slug == slug)
                .Select(x => new { x.Slug, EntityType = x.EntityTypeId, x.EntityId, x.Name })
                .FirstOrDefaultAsync();
            return entity == null ? NotFound() : Ok(entity);
        }
    }
}
