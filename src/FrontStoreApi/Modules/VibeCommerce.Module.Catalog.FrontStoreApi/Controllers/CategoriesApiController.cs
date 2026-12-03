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
    [Route(Prefix + "/categories")]
    public class CategoriesApiController : StoreApiControllerBase
    {
        private readonly IRepository<Category> _categoryRepository;
        private readonly IMediaService _mediaService;
        private readonly IContentLocalizationService _contentLocalizationService;

        public CategoriesApiController(IRepository<Category> categoryRepository, IMediaService mediaService, IContentLocalizationService contentLocalizationService)
        {
            _categoryRepository = categoryRepository;
            _mediaService = mediaService;
            _contentLocalizationService = contentLocalizationService;
        }

        /// <summary>All published categories as a flat list (build the tree from parentId; higher displayOrder first, like the storefront menu).</summary>
        [HttpGet]
        public async Task<IList<CategoryDto>> List()
        {
            var categories = await _categoryRepository.Query()
                .Include(x => x.ThumbnailImage)
                .Where(x => x.IsPublished && !x.IsDeleted)
                .OrderByDescending(x => x.DisplayOrder).ThenBy(x => x.Name)
                .ToListAsync();
            var name = _contentLocalizationService.GetLocalizationFunction<Category>();
            return categories.Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = name(c.Id, nameof(c.Name), c.Name),
                Slug = c.Slug,
                ParentId = c.ParentId,
                DisplayOrder = c.DisplayOrder,
                IncludeInMenu = c.IncludeInMenu,
                ThumbnailUrl = c.ThumbnailImage == null ? null : AbsoluteUrl(_mediaService.GetThumbnailUrl(c.ThumbnailImage))
            }).ToList();
        }

        [HttpGet("{id:long}")]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CategoryDetailDto>> Get(long id)
        {
            var c = await _categoryRepository.Query().Include(x => x.ThumbnailImage).FirstOrDefaultAsync(x => x.Id == id && x.IsPublished && !x.IsDeleted);
            if (c == null)
            {
                return NotFound();
            }

            return new CategoryDetailDto
            {
                Id = c.Id,
                Name = _contentLocalizationService.GetLocalizedProperty(c, nameof(c.Name), c.Name),
                Slug = c.Slug,
                ParentId = c.ParentId,
                DisplayOrder = c.DisplayOrder,
                IncludeInMenu = c.IncludeInMenu,
                ThumbnailUrl = c.ThumbnailImage == null ? null : AbsoluteUrl(_mediaService.GetThumbnailUrl(c.ThumbnailImage)),
                Description = _contentLocalizationService.GetLocalizedProperty(c, nameof(c.Description), c.Description),
                Meta = new MetaDto { Title = c.MetaTitle, Keywords = c.MetaKeywords, Description = c.MetaDescription }
            };
        }
    }
}
