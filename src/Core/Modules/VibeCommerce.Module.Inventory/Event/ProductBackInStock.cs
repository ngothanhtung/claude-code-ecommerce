using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;

namespace VibeCommerce.Module.Inventory.Event;

public class ProductBackInStock : IDomainEvent
{
    public long ProductId { get; set; }
}
