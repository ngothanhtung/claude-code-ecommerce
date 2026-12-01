using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace VibeCommerce.Module.Inventory.Services
{
    public interface IStockSubscriptionService
    {
        Task ProductBackInStockSubscribeAsync(long productId, string customerEmail);

        Task ProductBackInStockSendNotificationsAsync(long productId);
    }
}
