using System.Threading;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Module.Core.Events;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.ShoppingCart.Services;

namespace VibeCommerce.Module.ShoppingCart.Events;

public class UserSignedInHandler(IWorkContext workContext, ICartService cartService) : IDomainEventHandler<UserSignedIn>
{
    private readonly IWorkContext _workContext = workContext;
    private readonly ICartService _cartService = cartService;

    public async Task Handle(UserSignedIn user, CancellationToken cancellationToken)
    {
        // Move the guest's cart (if this browser / client had one) to the account that just signed in.
        var guestUser = await _workContext.FindGuestUser();
        if (guestUser != null && guestUser.Id != user.UserId)
        {
            await _cartService.MigrateCart(guestUser.Id, user.UserId);
        }
    }
}
