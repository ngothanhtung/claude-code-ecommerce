using System.Threading.Tasks;
using VibeCommerce.Module.News.Models;

namespace VibeCommerce.Module.News.Services
{
    public interface INewsItemService
    {
        void Create(NewsItem newsItem);

        void Update(NewsItem newsItem);

        Task Delete(long id);

        Task Delete(NewsItem newsItem);
    }
}
