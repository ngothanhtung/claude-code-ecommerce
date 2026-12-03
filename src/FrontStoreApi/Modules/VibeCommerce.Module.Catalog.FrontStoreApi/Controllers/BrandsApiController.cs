using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.FrontStoreApi.ViewModels;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.FrontStoreApi.Controllers;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Catalog.FrontStoreApi.Controllers
{
    [Route(Prefix + "/brands")]
    public class BrandsApiController : StoreApiControllerBase
    {
        private readonly IRepository<Brand> _brandRepository;
        private readonly IContentLocalizationService _contentLocalizationService;

        public BrandsApiController(IRepository<Brand> brandRepository, IContentLocalizationService contentLocalizationService)
        {
            _brandRepository = brandRepository;
            _contentLocalizationService = contentLocalizationService;
        }

        [HttpGet]
        public async Task<IList<BrandDto>> List()
        {
            var brands = await _brandRepository.Query().Where(x => x.IsPublished && !x.IsDeleted).OrderBy(x => x.Name).ToListAsync();
            return brands.Select(Map).ToList();
        }

        [HttpGet("{id:long}")]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<BrandDto>> Get(long id)
        {
            var brand = await _brandRepository.Query().FirstOrDefaultAsync(x => x.Id == id && x.IsPublished && !x.IsDeleted);
            return brand == null ? NotFound() : Map(brand);
        }

        private BrandDto Map(Brand b) => new BrandDto
        {
            Id = b.Id,
            Name = _contentLocalizationService.GetLocalizedProperty(b, nameof(b.Name), b.Name),
            Slug = b.Slug,
            Description = _contentLocalizationService.GetLocalizedProperty(b, nameof(b.Description), b.Description)
        };
    }
}
