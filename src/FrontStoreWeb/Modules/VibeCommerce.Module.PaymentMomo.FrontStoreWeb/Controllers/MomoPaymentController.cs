using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.PaymentMomo.Models;
using VibeCommerce.Module.Payments.FrontStoreWeb;
using VibeCommerce.Module.Payments.FrontStore.Services;

namespace VibeCommerce.Module.PaymentMomo.FrontStoreWeb.Controllers
{
    [Authorize]
    [ApiExplorerSettings(IgnoreApi = true)]
    [Area("PaymentMomo")]
    public class MomoPaymentController : Controller
    {
        private readonly IPaymentGatewayRegistry _gateways;
        private readonly IWorkContext _workContext;

        public MomoPaymentController(IPaymentGatewayRegistry gateways, IWorkContext workContext)
        {
            _gateways = gateways;
            _workContext = workContext;
        }

        private IPaymentGateway Gateway => _gateways.Find(PaymentProviderHelper.MomoPaymentProviderId);

        [HttpPost]
        public async Task<IActionResult> MomoCheckout(Guid checkoutId)
        {
            var currentUser = await _workContext.GetCurrentUser();
            var rootUrl = Request.GetFullHostingUrlRoot();
            var result = await Gateway.Pay(new PaymentRequest
            {
                CheckoutId = checkoutId,
                CustomerId = currentUser.Id,
                ReturnUrl = $"{rootUrl}/momo/result",
                NotifyUrl = $"{rootUrl}/momo/notify"
            });
            return this.ToPageResult(result, checkoutId);
        }

        [HttpGet("momo/result")]
        public async Task<IActionResult> Result()
        {
            var currentUser = await _workContext.GetCurrentUser();
            var result = await Gateway.Confirm(currentUser.Id, PaymentResults.RequestData(Request));
            return this.ToPageResult(result, Guid.Empty);
        }

        [AllowAnonymous]
        [IgnoreAntiforgeryToken]
        [HttpPost("momo/notify")]
        public async Task<IActionResult> Notify()
        {
            var data = Request.HasFormContentType
                ? PaymentResults.RequestData(Request)
                : PaymentData.FromJson(await new StreamReader(Request.Body).ReadToEndAsync());
            return await Gateway.Notify(data) ? NoContent() : BadRequest();
        }
    }
}
