using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Localization;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Core.Data;

namespace VibeCommerce.Module.Localization.BackOffice.Controllers
{
    /// <summary>
    /// Translations of content fields (t_vibecommerce_localization_localized_content_properties) for the entity types listed in
    /// <see cref="Types"/>. The storefront reads them through IContentLocalizationService; entity values are the
    /// default-language originals. Product, category, page and contact-area translations have their own endpoints.
    /// </summary>
    [Area("Localization")]
    [Authorize(Roles = "admin")]
    [Route("api/content-translations")]
    [ApiController]
    public class ContentTranslationApiController : ControllerBase
    {
        public sealed record FieldSpec(string Name, bool Html);

        /// <summary>URL type -> entity class name and translatable fields.</summary>
        private static readonly Dictionary<string, (string EntityType, FieldSpec[] Fields)> Types = new(StringComparer.OrdinalIgnoreCase)
        {
            ["news-item"] = ("NewsItem", new[] { new FieldSpec("Name", false), new FieldSpec("ShortContent", false), new FieldSpec("FullContent", true) }),
            ["news-category"] = ("NewsCategory", new[] { new FieldSpec("Name", false) }),
            ["brand"] = ("Brand", new[] { new FieldSpec("Name", false) }),
            ["menu-item"] = ("MenuItem", new[] { new FieldSpec("Name", false) }),
            ["widget"] = ("WidgetInstance", new[] { new FieldSpec("Name", false), new FieldSpec("HtmlData", true) }),
            ["product-attribute"] = ("ProductAttribute", new[] { new FieldSpec("Name", false) }),
            ["product-option"] = ("ProductOption", new[] { new FieldSpec("Name", false) }),
        };

        private readonly IRepository<LocalizedContentProperty> _repository;
        private readonly IRepositoryWithTypedId<Culture, string> _cultureRepository;
        private readonly VibeDbContext _db;

        public ContentTranslationApiController(IRepository<LocalizedContentProperty> repository, IRepositoryWithTypedId<Culture, string> cultureRepository, VibeDbContext db)
        {
            _repository = repository;
            _cultureRepository = cultureRepository;
            _db = db;
        }

        public sealed record FieldVm(string Name, bool Html, string Source, string Value);

        public sealed record TranslationVm(string EntityType, long EntityId, string Culture, IList<FieldVm> Fields);

        [HttpGet("{type}/{id:long}")]
        public async Task<IActionResult> Get(string type, long id, string culture)
        {
            if (!Types.TryGetValue(type, out var spec))
            {
                return NotFound();
            }

            var entity = await FindEntity(spec.EntityType, id);
            if (entity == null)
            {
                return NotFound();
            }

            var saved = await Saved(spec.EntityType, id, culture).ToListAsync();
            var fields = spec.Fields
                .Select(f => new FieldVm(f.Name, f.Html, entity.GetType().GetProperty(f.Name)?.GetValue(entity) as string, saved.FirstOrDefault(x => x.ProperyName == f.Name)?.Value))
                .ToList();
            return Ok(new TranslationVm(spec.EntityType, id, culture, fields));
        }

        /// <summary>Saves the translations in <paramref name="values"/> (field -> text); an empty value removes the translation.</summary>
        [HttpPut("{type}/{id:long}")]
        public async Task<IActionResult> Put(string type, long id, string culture, [FromBody] Dictionary<string, string> values)
        {
            if (!Types.TryGetValue(type, out var spec))
            {
                return NotFound();
            }

            if (string.IsNullOrEmpty(culture) || !await _cultureRepository.Query().AnyAsync(x => x.Id == culture))
            {
                return BadRequest(new { error = "Ngôn ngữ không tồn tại." });
            }

            if (string.Equals(culture, GlobalConfiguration.DefaultCulture, StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new { error = "Đây là ngôn ngữ mặc định: hãy sửa trực tiếp nội dung gốc." });
            }

            if (await FindEntity(spec.EntityType, id) == null)
            {
                return NotFound();
            }

            var saved = await Saved(spec.EntityType, id, culture).ToListAsync();
            foreach (var field in spec.Fields)
            {
                if (!values.TryGetValue(field.Name, out var value) && !values.TryGetValue(char.ToLowerInvariant(field.Name[0]) + field.Name[1..], out value))
                {
                    continue;
                }

                value = field.Html ? HtmlContent.Sanitize(value) : value?.Trim();
                var row = saved.FirstOrDefault(x => x.ProperyName == field.Name);
                if (string.IsNullOrWhiteSpace(value))
                {
                    if (row != null)
                    {
                        _repository.Remove(row);
                    }

                    continue;
                }

                if (row == null)
                {
                    row = new LocalizedContentProperty { EntityType = spec.EntityType, EntityId = id, CultureId = culture, ProperyName = field.Name };
                    _repository.Add(row);
                }

                row.Value = value;
            }

            await _repository.SaveChangesAsync();
            return Accepted();
        }

        private IQueryable<LocalizedContentProperty> Saved(string entityType, long id, string culture) =>
            _repository.Query().Where(x => x.EntityType == entityType && x.EntityId == id && x.CultureId == culture);

        private async Task<object> FindEntity(string entityType, long id)
        {
            var clrType = _db.Model.GetEntityTypes().Select(t => t.ClrType).FirstOrDefault(t => t.Name == entityType);
            return clrType == null ? null : await _db.FindAsync(clrType, id);
        }
    }
}
