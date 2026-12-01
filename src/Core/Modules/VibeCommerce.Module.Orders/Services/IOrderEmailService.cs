using System.Threading.Tasks;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Orders.Services
{
    public interface IOrderEmailService
    {
        Task SendEmailToUser(User user, Order order);
    }
}
