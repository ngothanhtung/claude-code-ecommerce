using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Cms.Models;
using VibeCommerce.Module.Core.FrontStoreApi.Controllers;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Cms.FrontStoreApi.Controllers
{
    [Route(Prefix + "/pages")]
    public class PagesApiController : StoreApiControllerBase
    {
        private readonly IRepository<Page> _pageRepository;
        private readonly IContentLocalizationService _contentLocalizationService;

        public PagesApiController(IRepository<Page> pageRepository, IContentLocalizationService contentLocalizationService)
        {
            _pageRepository = pageRepository;
            _contentLocalizationService = contentLocalizationService;
        }

        /// <summary>A published CMS page; <c>body</c> is sanitised HTML.</summary>
        [HttpGet("{id:long}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Get(long id)
        {
            var page = await _pageRepository.Query().FirstOrDefaultAsync(x => x.Id == id && x.IsPublished && !x.IsDeleted);
            if (page == null)
            {
                return NotFound();
            }

            return Ok(new
            {
                page.Id,
                Name = _contentLocalizationService.GetLocalizedProperty(page, nameof(page.Name), page.Name),
                page.Slug,
                Body = _contentLocalizationService.GetLocalizedProperty(page, nameof(page.Body), page.Body),
                Meta = new { Title = page.MetaTitle, Keywords = page.MetaKeywords, Description = page.MetaDescription }
            });
        }
    }
}
