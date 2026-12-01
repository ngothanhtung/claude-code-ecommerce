using System.Threading.Tasks;
using VibeCommerce.Module.Catalog.Models;

namespace VibeCommerce.Module.Catalog.Services
{
    public interface IProductService
    {
        void Create(Product product);

        void Update(Product product);

        Task Delete(Product product);
    }
}
