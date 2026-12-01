using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.ActivityLog.Models;
using VibeCommerce.Module.Core.Events;
using VibeCommerce.Module.Core.Extensions;

namespace VibeCommerce.Module.ActivityLog.Events
{
    public class EntityViewedHandler : INotificationHandler<EntityViewed>
    {
        private readonly IRepository<Activity> _activityRepository;
        private readonly IWorkContext _workContext;
        private const long EntityViewedActivityTypeId = 1;

        public EntityViewedHandler(IRepository<Activity> activityRepository, IWorkContext workcontext)
        {
            _activityRepository = activityRepository;
            _workContext = workcontext;
        }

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
}
