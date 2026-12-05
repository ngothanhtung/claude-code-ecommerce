using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Localization;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.Localization.BackOffice.ViewModels;

namespace VibeCommerce.Module.Localization.BackOffice.Services;

/// <summary>
/// Translations of content fields (t_vibecommerce_localization_localized_content_properties) for the entity types listed in
/// <see cref="Types"/>. The storefront reads them through IContentLocalizationService; entity values are the
/// default-language originals. Product, category, page and contact-area translations have their own endpoints.
/// </summary>
public interface IContentTranslationAdminService
{
    /// <summary>The entity's translatable fields in a language; null for an unknown type or entity.</summary>
    Task<ContentTranslationVm> Get(string type, long id, string culture);

    /// <summary>Saves the translations in <paramref name="values"/> (field -> text); an empty value removes the translation.</summary>
    Task<Result> Save(string type, long id, string culture, IDictionary<string, string> values);
}

public class ContentTranslationAdminService(
    IRepository<LocalizedContentProperty> repository,
    IRepositoryWithTypedId<Culture, string> cultureRepository,
    VibeDbContext db) : IContentTranslationAdminService
{
    private sealed record FieldSpec(string Name, bool Html);

    /// <summary>URL type -> entity class name and translatable fields.</summary>
    private static readonly Dictionary<string, (string EntityType, FieldSpec[] Fields)> Types = new(StringComparer.OrdinalIgnoreCase)
    {
        ["news-item"] = ("NewsItem", [new("Name", false), new("ShortContent", false), new("FullContent", true)]),
        ["news-category"] = ("NewsCategory", [new("Name", false)]),
        ["page-category"] = ("PageCategory", [new("Name", false), new("Description", false)]),
        ["brand"] = ("Brand", [new("Name", false)]),
        ["menu-item"] = ("MenuItem", [new("Name", false)]),
        ["widget"] = ("WidgetInstance", [new("Name", false), new("HtmlData", true)]),
        ["product-attribute"] = ("ProductAttribute", [new("Name", false)]),
        ["product-option"] = ("ProductOption", [new("Name", false)]),
        ["return-request-reason"] = ("ReturnRequestReason", [new("Name", false)]),
        ["return-request-action"] = ("ReturnRequestAction", [new("Name", false)]),
    };

    private readonly IRepository<LocalizedContentProperty> _repository = repository;
    private readonly IRepositoryWithTypedId<Culture, string> _cultureRepository = cultureRepository;
    private readonly VibeDbContext _db = db;

    public async Task<ContentTranslationVm> Get(string type, long id, string culture)
    {
        if (!Types.TryGetValue(type, out var spec) || await FindEntity(spec.EntityType, id) is not { } entity)
        {
            return null;
        }

        var saved = await Saved(spec.EntityType, id, culture).ToListAsync();
        var fields = spec.Fields
            .Select(f => new TranslationFieldVm(f.Name, f.Html, entity.GetType().GetProperty(f.Name)?.GetValue(entity) as string, saved.FirstOrDefault(x => x.ProperyName == f.Name)?.Value))
            .ToList();
        return new ContentTranslationVm(spec.EntityType, id, culture, fields);
    }

    public async Task<Result> Save(string type, long id, string culture, IDictionary<string, string> values)
    {
        if (!Types.TryGetValue(type, out var spec))
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (string.IsNullOrEmpty(culture) || !await _cultureRepository.Query().AnyAsync(x => x.Id == culture))
        {
            return Result.Fail("Ngôn ngữ không tồn tại.");
        }

        if (string.Equals(culture, GlobalConfiguration.DefaultCulture, StringComparison.OrdinalIgnoreCase))
        {
            return Result.Fail("Đây là ngôn ngữ mặc định: hãy sửa trực tiếp nội dung gốc.");
        }

        if (await FindEntity(spec.EntityType, id) == null)
        {
            return Result.Fail(ResultErrors.NotFound);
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
        return Result.Ok();
    }

    private IQueryable<LocalizedContentProperty> Saved(string entityType, long id, string culture) =>
        _repository.Query().Where(x => x.EntityType == entityType && x.EntityId == id && x.CultureId == culture);

    private async Task<object> FindEntity(string entityType, long id)
    {
        var clrType = _db.Model.GetEntityTypes().Select(t => t.ClrType).FirstOrDefault(t => t.Name == entityType);
        return clrType == null ? null : await _db.FindAsync(clrType, id);
    }
}
