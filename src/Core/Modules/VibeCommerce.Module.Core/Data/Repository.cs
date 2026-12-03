using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Core.Data;

public class Repository<T>(VibeDbContext context) : RepositoryWithTypedId<T, long>(context), IRepository<T>
   where T : class, IEntityWithTypedId<long>
{
}
