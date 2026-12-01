using System.Threading.Tasks;
using VibeCommerce.Module.Cms.Models;

namespace VibeCommerce.Module.Cms.Services
{
    public interface IPageService
    {
        Task Create(Page page);

        Task Update(Page page);

        Task Delete(Page page);
    }
}
