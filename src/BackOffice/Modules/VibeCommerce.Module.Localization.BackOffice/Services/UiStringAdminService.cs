using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Localization;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Localization.BackOffice.ViewModels;

namespace VibeCommerce.Module.Localization.BackOffice.Services;

/// <summary>UI strings (t_vibecommerce_localization_resources): the en-US rows are the key catalogue, other languages hold translations.</summary>
public interface IUiStringAdminService
{
    /// <summary>Every UI string of the current request language, by key.</summary>
    IDictionary<string, string> GetCurrentStrings();

    /// <summary>
    /// One page of UI strings for a culture: every key of the catalogue plus the keys translated in
    /// <paramref name="cultureId"/>; untranslated keys come back with Value = Key and IsTranslated = false.
    /// Joining, filtering, sorting and paging run in SQL.
    /// </summary>
    SmartTableResult<ResourceItemVm> GetGrid(string cultureId, SmartTableParam param);

    /// <summary>Saves translations; a value equal to its key is not stored as a new translation.</summary>
    Task Save(string cultureId, IList<ResourceItemVm> items);
}

public class UiStringAdminService(IStringLocalizerFactory stringLocalizerFactory, IRepository<Resource> resourceRepository) : IUiStringAdminService
{
    private readonly IStringLocalizerFactory _stringLocalizerFactory = stringLocalizerFactory;
    private readonly IRepository<Resource> _resourceRepository = resourceRepository;

    public IDictionary<string, string> GetCurrentStrings() =>
        _stringLocalizerFactory.Create(null).GetAllStrings().ToDictionary(x => x.Name, x => x.Value);

    public SmartTableResult<ResourceItemVm> GetGrid(string cultureId, SmartTableParam param)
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

        var search = param.ReadFilter<ResourceGridSearch>();
        if (!string.IsNullOrWhiteSpace(search.Text))
        {
            query = query.WhereContainsTextInAny(search.Text, x => x.Key, x => x.Value);
        }

        if (search.OnlyMissing == true)
        {
            query = query.Where(x => !x.IsTranslated);
        }

        return query.ToSmartTableResult(param);
    }

    public async Task Save(string cultureId, IList<ResourceItemVm> items)
    {
        var resources = await _resourceRepository.Query().Where(x => x.CultureId == cultureId).ToListAsync();
        foreach (var item in items)
        {
            var resource = resources.FirstOrDefault(x => x.Key == item.Key);
            if (resource != null)
            {
                resource.Value = item.Value;
            }
            else if (item.Key != item.Value)
            {
                _resourceRepository.Add(new Resource { CultureId = cultureId, Key = item.Key, Value = item.Value });
            }
        }

        await _resourceRepository.SaveChangesAsync();
    }
}
