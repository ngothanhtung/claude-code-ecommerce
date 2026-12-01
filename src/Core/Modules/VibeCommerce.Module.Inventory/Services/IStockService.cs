using VibeCommerce.Module.Inventory.Models;
using System.Threading.Tasks;

namespace VibeCommerce.Module.Inventory.Services
{
    public interface IStockService
    {
        Task AddAllProduct(Warehouse warehouse);

        Task UpdateStock(StockUpdateRequest stockUpdateRequest);
    }
}
