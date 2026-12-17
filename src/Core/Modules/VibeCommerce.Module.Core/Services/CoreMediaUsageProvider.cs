using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.Services;

/// <summary>Library images in widgets (HTML and rich-text blocks), settings holding editor HTML (affiliate terms) and affiliate notes.</summary>
public class CoreMediaUsageProvider(
    IRepository<WidgetInstance> widgetRepository,
    IRepositoryWithTypedId<AppSetting, string> settingRepository,
    IRepository<Affiliate> affiliateRepository) : IMediaUsageProvider
{
    private readonly IRepository<WidgetInstance> _widgetRepository = widgetRepository;
    private readonly IRepositoryWithTypedId<AppSetting, string> _settingRepository = settingRepository;
    private readonly IRepository<Affiliate> _affiliateRepository = affiliateRepository;

    public async Task<IReadOnlyList<MediaUsage>> FindUsages(string fileName)
    {
        var widgets = await _widgetRepository.Query()
            .Where(x => x.HtmlData.Contains(fileName) || x.Data.Contains(fileName))
            .Select(x => new MediaUsage("widget", x.Id, x.Name, false))
            .ToListAsync();

        var settings = await _settingRepository.Query()
            .Where(x => x.Value.Contains(fileName))
            .Select(x => x.Id)
            .ToListAsync();

        var affiliates = await _affiliateRepository.Query()
            .Where(x => x.AdminComment.Contains(fileName))
            .Select(x => new MediaUsage("affiliate", x.Id, x.Address.ContactName ?? x.Email, x.IsDeleted))
            .ToListAsync();

        // Settings have string keys: the key is the title, the id is not used.
        return [.. widgets, .. settings.Select(key => new MediaUsage("setting", 0, key)), .. affiliates];
    }
}
