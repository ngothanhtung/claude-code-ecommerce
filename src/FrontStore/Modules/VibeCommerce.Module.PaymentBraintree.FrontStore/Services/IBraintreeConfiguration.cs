using Braintree;
using System.Threading.Tasks;

namespace VibeCommerce.Module.PaymentBraintree.FrontStore.Services
{
    public interface IBraintreeConfiguration
    {
        string Environment { get; }

        string MerchantId { get; }

        string PublicKey { get; }

        string PrivateKey { get; }

        Task<IBraintreeGateway> BraintreeGateway();

        Task<string> GetClientToken();
    }
}
