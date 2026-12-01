using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Core.Data
{
    public class Repository<T> : RepositoryWithTypedId<T, long>, IRepository<T>
       where T : class, IEntityWithTypedId<long>
    {
        public Repository(VibeDbContext context) : base(context)
        {
        }
    }
}
