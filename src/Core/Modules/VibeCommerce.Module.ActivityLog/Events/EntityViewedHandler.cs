using System;
using System.Threading;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.ActivityLog.Models;
using VibeCommerce.Module.Core.Events;
using VibeCommerce.Module.Core.Extensions;

namespace VibeCommerce.Module.ActivityLog.Events;

public class EntityViewedHandler(IRepository<Activity> activityRepository, IWorkContext workcontext) : IDomainEventHandler<EntityViewed>
{
    private readonly IRepository<Activity> _activityRepository = activityRepository;
    private readonly IWorkContext _workContext = workcontext;
    private const long EntityViewedActivityTypeId = 1;

    public async Task Handle(EntityViewed notification, CancellationToken cancellationToken)
    {
        var user = await _workContext.GetCurrentUser();
        var activity = new Activity
        {
            ActivityTypeId = EntityViewedActivityTypeId,
            EntityId = notification.EntityId,
            EntityTypeId = notification.EntityTypeId,
            UserId = user.Id,
            CreatedOn = DateTimeOffset.UtcNow
        };

        _activityRepository.Add(activity);
    }
}
