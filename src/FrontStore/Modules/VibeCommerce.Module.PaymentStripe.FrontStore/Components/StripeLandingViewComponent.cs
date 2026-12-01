using System;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Helpers;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Checkouts.Services;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStore.Extensions;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Payments.Models;
using VibeCommerce.Module.PaymentStripe.FrontStore.ViewModels;
using VibeCommerce.Module.PaymentStripe.ViewModels;
using VibeCommerce.Module.PaymentStripe.Models;
using VibeCommerce.Module.ShoppingCart.Services;

namespace VibeCommerce.Module.PaymentStripe.FrontStore.Components
{
    public class StripeLandingViewComponent : ViewComponent
    {
        private readonly ICheckoutService _checkoutService;
        private readonly IWorkContext _workContext;
        private readonly IRepositoryWithTypedId<PaymentProvider, string> _paymentProviderRepository;
        private readonly ICurrencyService _currencyService;

        public StripeLandingViewComponent(ICheckoutService checkoutService, IWorkContext workContext, IRepositoryWithTypedId<PaymentProvider, string> paymentProviderRepository, ICurrencyService currencyService)

        {
            _checkoutService = checkoutService;
            _workContext = workContext;
            _paymentProviderRepository = paymentProviderRepository;
            _currencyService = currencyService;
        }

        public async Task<IViewComponentResult> InvokeAsync(Guid checkoutId)
        {
            var stripeProvider = await _paymentProviderRepository.Query().FirstOrDefaultAsync(x => x.Id == PaymentProviderHelper.StripeProviderId);
            var stripeSetting = JsonConvert.DeserializeObject<StripeConfigForm>(stripeProvider.AdditionalSettings);
            var curentUser = await _workContext.GetCurrentUser();
            var cart = await _checkoutService.GetCheckoutDetails(checkoutId);
            var zeroDecimalAmount = cart.OrderTotal;
            if(!CurrencyHelper.IsZeroDecimalCurrencies(_currencyService.CurrencyCulture))
            {
                zeroDecimalAmount = zeroDecimalAmount * 100;
            }

            var regionInfo = new RegionInfo(_currencyService.CurrencyCulture.LCID);
            var model = new StripeCheckoutForm();
            model.PublicKey = stripeSetting.PublicKey;
            model.Amount = (long)zeroDecimalAmount;
            model.ISOCurrencyCode = regionInfo.ISOCurrencySymbol;
            model.CheckoutId = checkoutId;

            return View(this.GetViewPath(), model);
        }
    }
}
