using System.Threading.Tasks;
using VibeCommerce.Module.News.Models;

namespace VibeCommerce.Module.News.Services
{
    public interface INewsCategoryService
    {
        Task Create(NewsCategory category);

        Task Update(NewsCategory category);

        Task Delete(long id);

        Task Delete(NewsCategory category);
    }
}
