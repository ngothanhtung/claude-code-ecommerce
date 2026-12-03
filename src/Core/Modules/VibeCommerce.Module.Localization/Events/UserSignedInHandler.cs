using System.Threading;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Events;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Localization.Events;

public class UserSignedInHandler(IWorkContext workContext, IRepositoryWithTypedId<User, long> userRepository) : IDomainEventHandler<UserSignedIn>
{
    private readonly IWorkContext _workContext = workContext;
    private readonly IRepositoryWithTypedId<User, long> _userRepository = userRepository;

    public async Task Handle(UserSignedIn user, CancellationToken cancellationToken)
    {
        // Keep the language the guest was browsing in; nothing to copy without a guest (back office, API clients).
        var guestUser = await _workContext.FindGuestUser();
        if (guestUser == null || guestUser.Id == user.UserId || string.IsNullOrEmpty(guestUser.Culture))
        {
            return;
        }

        var signedInUser = await _userRepository.Query().SingleAsync(u => u.Id == user.UserId);
        signedInUser.Culture = guestUser.Culture;
        await _userRepository.SaveChangesAsync();
    }
}
