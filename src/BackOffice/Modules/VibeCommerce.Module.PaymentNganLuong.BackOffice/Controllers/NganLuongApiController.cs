using VibeCommerce.Infrastructure.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Payments.Models;
using VibeCommerce.Module.PaymentNganLuong.ViewModels;
using VibeCommerce.Module.PaymentNganLuong.Models;

namespace VibeCommerce.Module.PaymentNganLuong.BackOffice.Controllers
{
    [Area("PaymentNganLuong")]
    [Authorize(Roles = "admin")]
    [Route("api/ngan-luong")]
    public class NganLuongApiController : Controller
    {
        private readonly IRepositoryWithTypedId<PaymentProvider, string> _paymentProviderRepository;

        public NganLuongApiController(IRepositoryWithTypedId<PaymentProvider, string> paymentProviderRepository)
        {
            _paymentProviderRepository = paymentProviderRepository;
        }

        [HttpGet("config")]
        public async Task<IActionResult> Config()
        {
            var nganLuongProvider = await _paymentProviderRepository.Query().FirstOrDefaultAsync(x => x.Id == PaymentProviderHelper.NganLuongPaymentProviderId);
            var model = VibeJson.Deserialize<NganLuongConfigForm>(nganLuongProvider.AdditionalSettings);
            return Ok(model);
        }

        [HttpPut("config")]
        public async Task<IActionResult> Config([FromBody] NganLuongConfigForm model)
        {
            if (ModelState.IsValid)
            {
                var nganLuongProvider = await _paymentProviderRepository.Query().FirstOrDefaultAsync(x => x.Id == PaymentProviderHelper.NganLuongPaymentProviderId);
                nganLuongProvider.AdditionalSettings = VibeJson.Serialize(model);
                await _paymentProviderRepository.SaveChangesAsync();
                return Accepted();
            }

            return BadRequest(ModelState);
        }
    }
}
