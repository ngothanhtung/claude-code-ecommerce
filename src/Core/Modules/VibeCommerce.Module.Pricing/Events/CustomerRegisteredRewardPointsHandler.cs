using System.Threading;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Module.Core.Events;
using VibeCommerce.Module.Pricing.Models;
using VibeCommerce.Module.Pricing.Services;

namespace VibeCommerce.Module.Pricing.Events;

/// <summary>Gives a new account the registration points.</summary>
public class CustomerRegisteredRewardPointsHandler(IRewardPointsService rewardPoints) : IDomainEventHandler<CustomerRegistered>
{
    private readonly IRewardPointsService _rewardPoints = rewardPoints;

    public async Task Handle(CustomerRegistered domainEvent, CancellationToken cancellationToken)
    {
        var settings = _rewardPoints.Settings;
        if (!settings.Enabled || settings.PointsForRegistration <= 0)
        {
            return;
        }

        await _rewardPoints.Add(domainEvent.UserId, settings.PointsForRegistration, RewardPointsType.Registration,
            settings.RegistrationPointsValidityDays, activateNow: false);
    }
}
