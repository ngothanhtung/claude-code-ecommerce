using System.Threading.Tasks;
using VibeCommerce.Module.News.Models;

namespace VibeCommerce.Module.News.Services;

public interface INewsItemService
{
    Task Create(NewsItem newsItem);

    Task Update(NewsItem newsItem);

    Task Delete(long id);

    Task Delete(NewsItem newsItem);
}
