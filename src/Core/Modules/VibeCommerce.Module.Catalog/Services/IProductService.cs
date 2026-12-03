using System.Threading.Tasks;
using VibeCommerce.Module.Catalog.Models;

namespace VibeCommerce.Module.Catalog.Services;

public interface IProductService
{
    Task Create(Product product);

    Task Update(Product product);

    Task Delete(Product product);
}
