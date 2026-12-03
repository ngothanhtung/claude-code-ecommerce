using System.Threading.Tasks;
using VibeCommerce.Module.Inventory.Models;

namespace VibeCommerce.Module.Inventory.Services;

public interface IStockService
{
    Task AddAllProduct(Warehouse warehouse);

    Task UpdateStock(StockUpdateRequest stockUpdateRequest);
}
