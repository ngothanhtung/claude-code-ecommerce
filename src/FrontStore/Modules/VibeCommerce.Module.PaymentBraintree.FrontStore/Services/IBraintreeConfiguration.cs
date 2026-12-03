using System.Threading.Tasks;
using Braintree;

namespace VibeCommerce.Module.PaymentBraintree.FrontStore.Services;

public interface IBraintreeConfiguration
{
    string Environment { get; }

    string MerchantId { get; }

    string PublicKey { get; }

    string PrivateKey { get; }

    Task<IBraintreeGateway> BraintreeGateway();

    Task<string> GetClientToken();
}
