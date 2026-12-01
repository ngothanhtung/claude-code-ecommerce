using System.Threading.Tasks;
using VibeCommerce.Module.Catalog.Models;

namespace VibeCommerce.Module.Catalog.Services
{
    public interface IBrandService
    {
        Task Create(Brand brand);

        Task Update(Brand brand);

        Task Delete(long id);

        Task Delete(Brand brand);
    }
}
