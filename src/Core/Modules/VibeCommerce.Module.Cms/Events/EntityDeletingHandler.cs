using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Cms.Models;
using VibeCommerce.Module.Core.Events;

namespace VibeCommerce.Module.Cms.Events;

public class EntityDeletingHandler(IRepository<MenuItem> menuItemRepository) : IDomainEventHandler<EntityDeleting>
{
    private readonly IRepository<MenuItem> _menuItemRepository = menuItemRepository;

    public async Task Handle(EntityDeleting notification, CancellationToken cancellationToken)
    {
        var items = await _menuItemRepository.Query().Where(x => x.EntityId == notification.EntityId).ToListAsync(cancellationToken);
        foreach (var item in items)
        {
            _menuItemRepository.Remove(item);
        }
    }
}
