using System.Threading.Tasks;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.Extensions
{
    public interface IWorkContext
    {
        string GetCurrentHostName();

        Task<User> GetCurrentUser();
    }
}
