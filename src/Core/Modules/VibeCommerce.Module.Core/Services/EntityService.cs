using System.Linq;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Events;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.Services;

public class EntityService(IRepository<Entity> entityRepository, IDomainEventPublisher events) : IEntityService
{
    private readonly IRepository<Entity> _entityRepository = entityRepository;
    private readonly IDomainEventPublisher _events = events;

    public string ToSafeSlug(string slug, long entityId, string entityTypeId)
    {
        var i = 2;
        while (true)
        {
            var lowered = slug.ToLowerInvariant();
            var entity = _entityRepository.Query().FirstOrDefault(x => x.Slug.ToLower() == lowered);
            if (entity != null && !(entity.EntityId == entityId && entity.EntityTypeId == entityTypeId))
            {
                slug = $"{slug}-{i}";
                i++;
            }
            else
            {
                break;
            }
        }

        return slug;
    }

    public Entity Get(long entityId, string entityTypeId)
    {
        return _entityRepository.Query().FirstOrDefault(x => x.EntityId == entityId && x.EntityTypeId == entityTypeId);
    }

    public void Add(string name, string slug, long entityId, string entityTypeId)
    {
        var entity = new Entity
        {
            Name = name,
            Slug = slug,
            EntityId = entityId,
            EntityTypeId = entityTypeId
        };

        _entityRepository.Add(entity);
    }

    public void Update(string newName, string newSlug, long entityId, string entityTypeId)
    {
        var entity = _entityRepository.Query().First(x => x.EntityId == entityId && x.EntityTypeId == entityTypeId);
        entity.Name = newName;
        entity.Slug = newSlug;
    }

    public async Task Remove(long entityId, string entityTypeId)
    {
        var entity = _entityRepository.Query().FirstOrDefault(x => x.EntityId == entityId && x.EntityTypeId == entityTypeId);

        if (entity != null)
        {
             await _events.Publish(new EntityDeleting { EntityId = entity.Id });
            _entityRepository.Remove(entity);
        }
    }
}
