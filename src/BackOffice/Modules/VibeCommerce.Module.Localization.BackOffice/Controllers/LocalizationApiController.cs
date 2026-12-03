using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Localization;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Localization.BackOffice.ViewModels;

namespace VibeCommerce.Module.Localization.BackOffice.Controllers
{
    [Area("Localization")]
    [Authorize(Roles = "admin, vendor")]
    [Route("api/localization")]
    public class LocalizationApiController : Controller
    {
        private readonly IStringLocalizer _localizer;
        private readonly IRepository<Resource> _resourceRepository;
        private readonly IRepositoryWithTypedId<Culture, string> _cultureRepository;

        public LocalizationApiController(IStringLocalizerFactory stringLocalizerFactory, IRepository<Resource> resourceRepository, IRepositoryWithTypedId<Culture, string> cultureRepository)
        {
            _localizer = stringLocalizerFactory.Create(null);
            _resourceRepository = resourceRepository;
            _cultureRepository = cultureRepository;
        }

        [HttpGet("get-translation")]
        public IActionResult GetTranslation()
        {
            var strings = _localizer.GetAllStrings().ToDictionary(x => x.Name, x => x.Value);
            return Json(strings);
        }

        /// <summary>Languages content can be translated into: all but the default one (entity content is written in it).</summary>
        [HttpGet("get-cultures")]
        public async Task<IActionResult> GetCultures()
        {
            var cultures = await _cultureRepository.Query().Where(x => x.Id != GlobalConfiguration.DefaultCulture).ToListAsync();
            return Ok(cultures);
        }

        /// <summary>
        /// One page of UI strings for a culture: every key of the catalogue (SourceCulture rows) plus the keys translated in
        /// <paramref name="cultureId"/>; untranslated keys come back with Value = Key and IsTranslated = false.
        /// Search: Text (key or translation), OnlyMissing. Joining, filtering, sorting and paging run in SQL.
        /// </summary>
        [HttpPost("resources/grid")]
        [Authorize(Roles = "admin")]
        public IActionResult GetResourcesGrid(string cultureId, [FromBody] SmartTableParam param)
        {
            var translated = _resourceRepository.Query().Where(x => x.CultureId == cultureId);
            var keys = translated.Select(x => x.Key)
                .Union(_resourceRepository.Query().Where(x => x.CultureId == GlobalConfiguration.SourceCulture).Select(x => x.Key));

            var query =
                from key in keys
                join resource in translated on key equals resource.Key into matches
                from resource in matches.DefaultIfEmpty()
                select new ResourceItemVm
                {
                    Id = key,
                    Key = key,
                    Value = resource != null ? resource.Value : key,
                    CultureId = cultureId,
                    IsTranslated = resource != null
                };

            {
                var search = param.ReadFilter<ResourceGridSearch>();
                if (!string.IsNullOrWhiteSpace(search.Text))
                {
                    query = query.WhereContainsTextInAny(search.Text, x => x.Key, x => x.Value);
                }

                if (search.OnlyMissing == true)
                {
                    query = query.Where(x => !x.IsTranslated);
                }
            }

            return Json(query.ToSmartTableResult(param));
        }

        [HttpPost("update-resources")]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> UpdateResource(string cultureId, [FromBody] IList<ResourceItemVm> model)
        {
            var resources = await _resourceRepository.Query().Where(x => x.CultureId == cultureId).ToListAsync();

            foreach (var resourceItemForm in model)
            {
                var resource = resources.FirstOrDefault(x => x.Key == resourceItemForm.Key);
                if (resource != null)
                {
                    resource.Value = resourceItemForm.Value;
                }
                else if (resourceItemForm.Key != resourceItemForm.Value)
                {
                    _resourceRepository.Add(new Resource
                    {
                        CultureId = cultureId,
                        Key = resourceItemForm.Key,
                        Value = resourceItemForm.Value
                    });
                }
            }

            _resourceRepository.SaveChanges();
            return Accepted();
        }

        /// <summary>Filter values of the grid (search.predicateObject).</summary>
        public sealed class ResourceGridSearch
        {
            public string Text { get; set; }

            public bool? OnlyMissing { get; set; }
        }
    }
}
