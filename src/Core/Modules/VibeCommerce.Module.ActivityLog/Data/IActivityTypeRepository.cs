using System.Linq;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.ActivityLog.Models;

namespace VibeCommerce.Module.ActivityLog.Data
{
    public interface IActivityTypeRepository : IRepository<Activity>
    {
        IQueryable<MostViewEntityDto> List();
    }
}
