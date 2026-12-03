using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.PaymentNganLuong.Models;
using VibeCommerce.Module.PaymentNganLuong.ViewModels;
using VibeCommerce.Module.Payments.Models;

namespace VibeCommerce.Module.PaymentNganLuong.FrontStoreWeb.Components;

public class NganLuongLandingViewComponent(IRepositoryWithTypedId<PaymentProvider, string> paymentProviderRepository) : ViewComponent
{
    private readonly IRepositoryWithTypedId<PaymentProvider, string> _paymentProviderRepository = paymentProviderRepository;

    public async Task<IViewComponentResult> InvokeAsync(Guid checkoutId)
    {
        var nganLuongProvider = await _paymentProviderRepository.Query().FirstOrDefaultAsync(x => x.Id == PaymentProviderHelper.NganLuongPaymentProviderId);
        var nganLuongSetting = VibeJson.Deserialize<NganLuongConfigForm>(nganLuongProvider.AdditionalSettings);

        return View(this.GetViewPath(), checkoutId);
    }
}
