using System.Threading;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.ShoppingCart.Models;

namespace VibeCommerce.Module.Orders.Events;

public class OrderCreatedClearCartHandler(IRepository<CartItem> cartItemRepository) : IDomainEventHandler<OrderCreated>
{
    private readonly IRepository<CartItem> _cartItemRepository = cartItemRepository;

    public async Task Handle(OrderCreated notification, CancellationToken cancellationToken)
    {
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
