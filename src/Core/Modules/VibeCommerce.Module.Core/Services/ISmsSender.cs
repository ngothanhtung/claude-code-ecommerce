using System.Threading.Tasks;

namespace VibeCommerce.Module.Core.Services
{
    public interface ISmsSender
    {
        Task SendSmsAsync(string number, string message);
    }
}