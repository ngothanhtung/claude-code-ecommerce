using System.Linq;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.Services
{
    public interface IWidgetInstanceService
    {
        IQueryable<WidgetInstance> GetPublished();
    }
}
