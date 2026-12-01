using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.PaymentNganLuong.Models;
using VibeCommerce.Module.PaymentNganLuong.ViewModels;
using VibeCommerce.Module.PaymentNganLuong.FrontStore.ViewModels;
using VibeCommerce.Module.Payments.Models;

namespace VibeCommerce.Module.PaymentNganLuong.FrontStore.Components
{
    public class NganLuongLandingViewComponent : ViewComponent
    {
        private readonly IRepositoryWithTypedId<PaymentProvider, string> _paymentProviderRepository;

        public NganLuongLandingViewComponent(IRepositoryWithTypedId<PaymentProvider, string> paymentProviderRepository)
        {
            _paymentProviderRepository = paymentProviderRepository;
        }

        public async Task<IViewComponentResult> InvokeAsync(Guid checkoutId)
        {
            var nganLuongProvider = await _paymentProviderRepository.Query().FirstOrDefaultAsync(x => x.Id == PaymentProviderHelper.NganLuongPaymentProviderId);
            var nganLuongSetting = JsonConvert.DeserializeObject<NganLuongConfigForm>(nganLuongProvider.AdditionalSettings);

            return View(this.GetViewPath(), checkoutId);
        }
    }
}
