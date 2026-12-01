using System.Collections.Generic;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Shipments.Models;

namespace VibeCommerce.Module.Shipments.Services
{
    public interface IShipmentService
    {
        Task<IList<ShipmentItemVm>> GetShipmentItem(long orderId);

        Task<IList<ShipmentItemVm>> GetItemToShip(long orderId, long warehouseId);

        Task<Result> CreateShipment(Shipment shipment);
    }
}
