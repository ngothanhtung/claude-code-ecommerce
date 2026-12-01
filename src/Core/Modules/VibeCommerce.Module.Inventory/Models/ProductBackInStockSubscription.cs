using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Inventory.Models
{
    public class ProductBackInStockSubscription : EntityBase
    {
        public long ProductId { get; set; }

        public string CustomerEmail { get; set; }
    }
}
