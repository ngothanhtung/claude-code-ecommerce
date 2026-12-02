using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Localization;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Localization.BackOffice.Controllers
{
    /// <summary>
    /// The store's languages (t_vibecommerce_localization_cultures) and its default language (setting Global.DefaultCultureUI).
    /// Saving notifies both hosts (pg_notify), which reload their languages without a restart.
    /// </summary>
    [Area("Localization")]
    [Authorize(Roles = "admin")]
    [Route("api/languages")]
    [ApiController]
    public class LanguageApiController : ControllerBase
    {
        private const string DefaultSetting = "Global.DefaultCultureUI";

        private readonly IRepositoryWithTypedId<Culture, string> _cultureRepository;
        private readonly IRepository<Resource> _resourceRepository;
        private readonly IRepository<LocalizedContentProperty> _contentRepository;
        private readonly IRepositoryWithTypedId<AppSetting, string> _settingRepository;
        private readonly VibeDbContext _db;

        public LanguageApiController(
            IRepositoryWithTypedId<Culture, string> cultureRepository,
            IRepository<Resource> resourceRepository,
            IRepository<LocalizedContentProperty> contentRepository,
            IRepositoryWithTypedId<AppSetting, string> settingRepository,
            VibeDbContext db)
        {
            _cultureRepository = cultureRepository;
            _resourceRepository = resourceRepository;
            _contentRepository = contentRepository;
            _settingRepository = settingRepository;
            _db = db;
        }

        public sealed record LanguageVm(string Id, string Name, string NativeName, bool IsEnabled, bool IsDefault, bool IsSource,
            string UrlPrefix, int TranslatedStrings, int TotalStrings, int TranslatedContent);

        public sealed record LanguageForm(string Id, string Name);

        public sealed record LanguageUpdate(string Name, bool IsEnabled);

        [HttpGet]
        public async Task<IList<LanguageVm>> List()
        {
            var cultures = await _cultureRepository.Query().ToListAsync();
            var defaultId = await DefaultCultureId();
            var enabledIds = cultures.Where(c => c.IsEnabled).Select(c => c.Id).ToList();
            var total = await _resourceRepository.Query().CountAsync(x => x.CultureId == GlobalConfiguration.SourceCulture);
            var strings = await _resourceRepository.Query().GroupBy(x => x.CultureId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count);
            var content = await _contentRepository.Query().GroupBy(x => x.CultureId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count);

            return cultures
                .Select(c => new LanguageVm(
                    c.Id,
                    c.Name,
                    NativeName(c.Id),
                    c.IsEnabled,
                    c.Id == defaultId,
                    c.Id == GlobalConfiguration.SourceCulture,
                    c.Id == defaultId || !c.IsEnabled ? null : "/" + CulturePrefix.For(c.Id, enabledIds),
                    Math.Min(strings.GetValueOrDefault(c.Id), total),
                    total,
                    content.GetValueOrDefault(c.Id)))
                .OrderBy(l => l.IsDefault ? 0 : 1).ThenBy(l => l.Name)
                .ToList();
        }

        /// <summary>Languages that can still be added (specific .NET cultures not in the store yet).</summary>
        [HttpGet("available")]
        public async Task<IEnumerable<object>> Available()
        {
            var existing = (await _cultureRepository.Query().Select(c => c.Id).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            return CultureInfo.GetCultures(CultureTypes.SpecificCultures)
                .Where(c => !existing.Contains(c.Name) && c.Name.Contains('-'))
                .OrderBy(c => c.EnglishName)
                .Select(c => new { id = c.Name, name = NativeName(c.Name), englishName = c.EnglishName });
        }

        [HttpPost]
        public async Task<IActionResult> Add(LanguageForm form)
        {
            CultureInfo culture;
            try
            {
                culture = CultureInfo.GetCultureInfo(form.Id?.Trim() ?? string.Empty, predefinedOnly: true);
            }
            catch (CultureNotFoundException)
            {
                return BadRequest(new { error = $"'{form.Id}' không phải mã ngôn ngữ hợp lệ (ví dụ en-US, fr-FR)." });
            }

            if (culture.IsNeutralCulture || string.IsNullOrEmpty(culture.Name))
            {
                return BadRequest(new { error = "Hãy chọn ngôn ngữ kèm quốc gia, ví dụ en-US." });
            }

            if (await _cultureRepository.Query().AnyAsync(x => x.Id == culture.Name))
            {
                return BadRequest(new { error = $"Cửa hàng đã có ngôn ngữ {culture.Name}." });
            }

            _cultureRepository.Add(new Culture(culture.Name)
            {
                Name = string.IsNullOrWhiteSpace(form.Name) ? NativeName(culture.Name) : form.Name.Trim(),
                IsEnabled = true,
            });
            await _cultureRepository.SaveChangesAsync();

            // Strings shipped with the code for this language, if any (vi-VN is bundled).
            LocalizationSeed.Apply(_db);
            return Ok();
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(string id, LanguageUpdate model)
        {
            var culture = await _cultureRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
            if (culture == null)
            {
                return NotFound();
            }

            if (!model.IsEnabled && culture.IsEnabled)
            {
                if (culture.Id == await DefaultCultureId())
                {
                    return BadRequest(new { error = "Không thể tắt ngôn ngữ mặc định. Hãy chọn ngôn ngữ mặc định khác trước." });
                }
            }

            if (!string.IsNullOrWhiteSpace(model.Name))
            {
                culture.Name = model.Name.Trim();
            }

            culture.IsEnabled = model.IsEnabled;
            await _cultureRepository.SaveChangesAsync();
            return Ok();
        }

        /// <summary>Makes <paramref name="id"/> the default language: no URL prefix, and the language entity content is written in.</summary>
        [HttpPost("{id}/default")]
        public async Task<IActionResult> SetDefault(string id)
        {
            var culture = await _cultureRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
            if (culture == null)
            {
                return NotFound();
            }

            if (!culture.IsEnabled)
            {
                return BadRequest(new { error = "Hãy bật ngôn ngữ này trước khi đặt làm mặc định." });
            }

            var setting = await _settingRepository.Query().FirstOrDefaultAsync(x => x.Id == DefaultSetting);
            if (setting == null)
            {
                _settingRepository.Add(new AppSetting(DefaultSetting) { Module = "Core", IsVisibleInCommonSettingPage = false, Value = culture.Id });
            }
            else
            {
                setting.Value = culture.Id;
            }

            await _settingRepository.SaveChangesAsync();
            return Ok();
        }

        /// <summary>Deletes a language with its UI-string and content translations.</summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id)
        {
            var culture = await _cultureRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
            if (culture == null)
            {
                return NotFound();
            }

            if (culture.Id == GlobalConfiguration.SourceCulture)
            {
                return BadRequest(new { error = "en-US là ngôn ngữ gốc của các chuỗi trong mã nguồn nên không xoá được. Bạn có thể tắt nó." });
            }

            if (culture.Id == await DefaultCultureId())
            {
                return BadRequest(new { error = "Không thể xoá ngôn ngữ mặc định. Hãy chọn ngôn ngữ mặc định khác trước." });
            }

            await _resourceRepository.Query().Where(x => x.CultureId == id).ExecuteDeleteAsync();
            await _contentRepository.Query().Where(x => x.CultureId == id).ExecuteDeleteAsync();
            _cultureRepository.Remove(culture);
            await _cultureRepository.SaveChangesAsync();
            return NoContent();
        }

        private async Task<string> DefaultCultureId() =>
            await _settingRepository.Query().Where(x => x.Id == DefaultSetting).Select(x => x.Value).FirstOrDefaultAsync()
            ?? GlobalConfiguration.DefaultCulture;

        private static string NativeName(string cultureId)
        {
            try
            {
                var name = CultureInfo.GetCultureInfo(cultureId).NativeName;
                return name.Length > 0 ? char.ToUpper(name[0], CultureInfo.GetCultureInfo(cultureId)) + name[1..] : cultureId;
            }
            catch (CultureNotFoundException)
            {
                return cultureId;
            }
        }
    }
}
