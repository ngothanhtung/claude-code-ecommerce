using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Localization;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Localization.Services;

/// <summary>Library images in translated content (a product description, page body… in another language).</summary>
public class TranslationMediaUsageProvider(IRepository<LocalizedContentProperty> repository) : IMediaUsageProvider
{
    private readonly IRepository<LocalizedContentProperty> _repository = repository;

    public async Task<IReadOnlyList<MediaUsage>> FindUsages(string fileName)
    {
        var rows = await _repository.Query()
            .Where(x => x.Value.Contains(fileName))
            .Select(x => new { x.EntityType, x.EntityId, x.CultureId, x.ProperyName })
            .ToListAsync();

        return [.. rows.Select(x => new MediaUsage("translation", x.EntityId, $"{x.EntityType} #{x.EntityId} · {x.CultureId} · {x.ProperyName}"))];
    }
}
