using System.Threading;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.ShoppingCart.Models;

namespace VibeCommerce.Module.Orders.Events;

public class OrderCreatedClearCartHandler(IRepository<CartItem> cartItemRepository) : IDomainEventHandler<OrderCreated>
{
    private readonly IRepository<CartItem> _cartItemRepository = cartItemRepository;

    public async Task Handle(OrderCreated notification, CancellationToken cancellationToken)
    {
        // A sale at the counter has nothing to do with the customer's online cart.
        if (notification.Order.SalesChannel == SalesChannel.Pos)
        {
            return;
        }

        foreach (var orderItem in notification.Order.OrderItems)
        {
            var cartItem = await _cartItemRepository.Query().FirstOrDefaultAsync(x => x.ProductId == orderItem.ProductId && x.CustomerId == notification.Order.CustomerId);
            if (cartItem != null)
            {
                _cartItemRepository.Remove(cartItem);
            }
        }

        await _cartItemRepository.SaveChangesAsync();
    }
}
