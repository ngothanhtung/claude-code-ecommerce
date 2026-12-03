using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.PaymentCashfree.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.PaymentCashfree.Models;
using VibeCommerce.Module.Payments.FrontStore.Services;

namespace VibeCommerce.Module.PaymentCashfree.FrontStoreWeb.Components
{
    public class CashfreeLandingViewComponent : ViewComponent
    {
        private readonly IPaymentGatewayRegistry _gateways;
        private readonly IWorkContext _workContext;

        public CashfreeLandingViewComponent(IPaymentGatewayRegistry gateways, IWorkContext workContext)
        {
            _gateways = gateways;
            _workContext = workContext;
        }

        public async Task<IViewComponentResult> InvokeAsync(Guid checkoutId)
        {
            var currentUser = await _workContext.GetCurrentUser();
            var prepared = await _gateways.Find(PaymentProviderHelper.CashfreeProviderId).Prepare(new PaymentRequest { CheckoutId = checkoutId, CustomerId = currentUser.Id });
            if (!prepared.Success)
            {
                return Content(string.Empty);
            }

            var values = prepared.Value;
            string Get(string key) => values[key]?.ToString();
            var model = new CashfreeCheckoutForm
            {
                AppId = Get("appId"),
                PaymentToken = Get("paymentToken"),
                OrderId = Get("orderId"),
                OrderAmount = Get("orderAmount"),
                CustomerName = Get("customerName"),
                CustomerEmail = Get("customerEmail"),
                CustomerPhone = Get("customerPhone"),
                Mode = Get("mode"),
                ReturnURL = Get("returnUrl"),
                NotifyURL = Get("notifyUrl")
            };

            return View(this.GetViewPath(), model);
        }
    }
}
