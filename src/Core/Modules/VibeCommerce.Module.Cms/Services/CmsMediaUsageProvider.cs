using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Cms.Models;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Cms.Services;

/// <summary>Library images in CMS page bodies.</summary>
public class CmsMediaUsageProvider(IRepository<Page> pageRepository) : IMediaUsageProvider
{
    private readonly IRepository<Page> _pageRepository = pageRepository;

    public async Task<IReadOnlyList<MediaUsage>> FindUsages(string fileName) =>
        await _pageRepository.Query()
            .Where(x => x.Body.Contains(fileName))
            .Select(x => new MediaUsage("page", x.Id, x.Name, x.IsDeleted))
            .ToListAsync();
}
