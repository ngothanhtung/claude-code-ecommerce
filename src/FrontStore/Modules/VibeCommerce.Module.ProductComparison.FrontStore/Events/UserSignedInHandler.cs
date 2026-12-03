using System.Threading;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Module.Core.Events;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.ProductComparison.FrontStore.Services;

namespace VibeCommerce.Module.ProductComparison.FrontStore.Events
{
    /// <summary>Moves the guest's comparison list to the account that signed in.</summary>
    public class UserSignedInHandler : IDomainEventHandler<UserSignedIn>
    {
        private readonly IWorkContext _workContext;
        private readonly IComparingProductService _comparingService;

        public UserSignedInHandler(IWorkContext workContext, IComparingProductService comparingService)
        {
            _workContext = workContext;
            _comparingService = comparingService;
        }

        public async Task Handle(UserSignedIn user, CancellationToken cancellationToken)
        {
            // After signing in, the current user is already the account: the guest comes from its token/cookie.
            var guestUser = await _workContext.FindGuestUser();
            if (guestUser == null || guestUser.Id == user.UserId)
            {
                return;
            }

            _comparingService.MigrateComparingProduct(guestUser.Id, user.UserId);
        }
    }
}
