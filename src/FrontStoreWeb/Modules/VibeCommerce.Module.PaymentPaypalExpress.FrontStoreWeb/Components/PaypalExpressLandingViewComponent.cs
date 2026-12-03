using VibeCommerce.Infrastructure.Json;
using System;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.PaymentPaypalExpress.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.PaymentPaypalExpress.Models;
using VibeCommerce.Module.PaymentPaypalExpress.ViewModels;
using VibeCommerce.Module.Payments.Models;

namespace VibeCommerce.Module.PaymentPaypalExpress.FrontStoreWeb.Components
{
    public class PaypalExpressLandingViewComponent : ViewComponent
    {
        private readonly IRepositoryWithTypedId<PaymentProvider, string> _paymentProviderRepository;
        private readonly ICurrencyService _currencyService;

        public PaypalExpressLandingViewComponent(IRepositoryWithTypedId<PaymentProvider, string> paymentProviderRepository, ICurrencyService currencyService)
        {
            _paymentProviderRepository = paymentProviderRepository;
            _currencyService = currencyService;
        }

        public async Task<IViewComponentResult> InvokeAsync(Guid checkoutId)
        {
            var provider = await _paymentProviderRepository.Query().AsNoTracking().FirstOrDefaultAsync(x => x.Id == PaymentProviderHelper.PaypalExpressProviderId);
            var setting = VibeJson.Deserialize<PaypalExpressConfigForm>(provider?.AdditionalSettings ?? "{}") ?? new PaypalExpressConfigForm();

            var model = new PaypalExpressCheckoutForm
            {
                ClientId = setting.ClientId,
                Currency = string.IsNullOrWhiteSpace(setting.CurrencyCode)
                    ? new RegionInfo(_currencyService.CurrencyCulture.LCID).ISOCurrencySymbol
                    : setting.CurrencyCode.Trim().ToUpperInvariant(),
                PaymentFee = setting.PaymentFee,
                CheckoutId = checkoutId
            };

            return View(this.GetViewPath(), model);
        }
    }
}
