using System.Threading.Tasks;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Vendors.Services
{
    public interface IVendorService
    {
        Task Create(Vendor brand);

        Task Update(Vendor brand);

        Task Delete(long id);

        Task Delete(Vendor brand);
    }
}
