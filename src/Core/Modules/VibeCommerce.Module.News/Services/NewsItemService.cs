using System.Linq;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.News.Models;

namespace VibeCommerce.Module.News.Services;

public class NewsItemService(IRepository<NewsItem> newsItemRepository, IEntityService entityService) : INewsItemService
{
    private const string NewsItemEntityTypeId = "NewsItem";

    private readonly IRepository<NewsItem> _newsItemRepository = newsItemRepository;
    private readonly IEntityService _entityService = entityService;

    public async Task Create(NewsItem newsItem)
    {
        if( newsItem != null)
        {
            using var transaction = _newsItemRepository.BeginTransaction();
            newsItem.Slug = _entityService.ToSafeSlug(newsItem.Slug, newsItem.Id, NewsItemEntityTypeId);
            _newsItemRepository.Add(newsItem);
            await _newsItemRepository.SaveChangesAsync();

            _entityService.Add(newsItem.Name, newsItem.Slug, newsItem.Id, NewsItemEntityTypeId);
            await _newsItemRepository.SaveChangesAsync();

            transaction.Commit();
        }
    }

    public async Task Update(NewsItem newsItem)
    {
        if (newsItem != null)
        {
            newsItem.Slug = _entityService.ToSafeSlug(newsItem.Slug, newsItem.Id, NewsItemEntityTypeId);
            _entityService.Update(newsItem.Name, newsItem.Slug, newsItem.Id, NewsItemEntityTypeId);
            await _newsItemRepository.SaveChangesAsync();
        }
    }

    public async Task Delete(long id)
    {
        var newsItem = _newsItemRepository.Query().First(x => x.Id == id);
        await Delete(newsItem);
    }

    public async Task Delete(NewsItem newsItem)
    {
        if (newsItem != null)
        {
            newsItem.IsDeleted = true;
            await _entityService.Remove(newsItem.Id, NewsItemEntityTypeId);
            await _newsItemRepository.SaveChangesAsync();
        }
    }
}
