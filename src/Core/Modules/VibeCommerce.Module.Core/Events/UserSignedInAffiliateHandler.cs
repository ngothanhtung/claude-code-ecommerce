using System.Threading;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Core.Events;

/// <summary>
/// The affiliate a guest came from follows them into the account they sign in to or register (the guest is a separate
/// user here): the latest affiliate link wins, as when a signed-in customer follows one.
/// </summary>
public class UserSignedInAffiliateHandler(IWorkContext workContext, IAffiliateService affiliateService) : IDomainEventHandler<UserSignedIn>
{
    private readonly IWorkContext _workContext = workContext;
    private readonly IAffiliateService _affiliateService = affiliateService;

    public async Task Handle(UserSignedIn domainEvent, CancellationToken cancellationToken)
    {
        var guest = await _workContext.FindGuestUser();
        if (guest?.AffiliateId != null && guest.Id != domainEvent.UserId)
        {
            await _affiliateService.AssignToCustomer(domainEvent.UserId, guest.AffiliateId.Value, guest.AffiliateAssignedOn);
        }
    }
}
