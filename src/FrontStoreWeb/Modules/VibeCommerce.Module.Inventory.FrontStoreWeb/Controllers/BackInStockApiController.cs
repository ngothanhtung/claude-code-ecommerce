using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Inventory.Services;

namespace VibeCommerce.Module.Inventory.FrontStoreWeb.Controllers
{
    /// <summary>"Notify me when it is back in stock" on the product page.</summary>
    [Route("api/stocks")]
    public class BackInStockApiController : Controller
    {
        private readonly IRepository<ProductBackInStockSubscription> _subscriptionRepository;
        private readonly IStockSubscriptionService _stockSubscriptionService;

        public BackInStockApiController(IRepository<ProductBackInStockSubscription> subscriptionRepository, IStockSubscriptionService stockSubscriptionService)
        {
            _subscriptionRepository = subscriptionRepository;
            _stockSubscriptionService = stockSubscriptionService;
        }

        [HttpPost("back-in-stock")]
        public async Task<IActionResult> BackInStockSubscribe(long productId, string customerEmail)
        {
            if (string.IsNullOrWhiteSpace(customerEmail) || !new EmailAddressAttribute().IsValid(customerEmail))
            {
                return BadRequest();
            }

            if (await _subscriptionRepository.Query().AnyAsync(o => o.ProductId == productId && o.CustomerEmail == customerEmail))
            {
                return Conflict();
            }

            await _stockSubscriptionService.ProductBackInStockSubscribeAsync(productId, customerEmail);
            return Ok();
        }
    }
}
