using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.News.Models;

namespace VibeCommerce.Module.News.Services;

/// <summary>Library images in news items (summary and full content).</summary>
public class NewsMediaUsageProvider(IRepository<NewsItem> newsItemRepository) : IMediaUsageProvider
{
    private readonly IRepository<NewsItem> _newsItemRepository = newsItemRepository;

    public async Task<IReadOnlyList<MediaUsage>> FindUsages(string fileName) =>
        await _newsItemRepository.Query()
            .Where(x => x.ShortContent.Contains(fileName) || x.FullContent.Contains(fileName))
            .Select(x => new MediaUsage("news", x.Id, x.Name, x.IsDeleted))
            .ToListAsync();
}
