using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using VibeCommerce.Module.Core.FrontStoreApi;
using VibeCommerce.Module.Core.FrontStoreApi.Controllers;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Pricing.Services;

namespace VibeCommerce.Module.Checkouts.FrontStoreApi.Controllers;

/// <summary>Gift card balance lookup (when the store allows it), rate limited (RateLimits.GiftCards).</summary>
[Route(Prefix + "/gift-cards")]
public class GiftCardsApiController(IGiftCardService giftCards, ICurrencyService currencyService) : StoreApiControllerBase
{
    private readonly IGiftCardService _giftCards = giftCards;
    private readonly ICurrencyService _currencyService = currencyService;

    public class BalanceRequest
    {
        [Required]
        [StringLength(64)]
        public string Code { get; set; }
    }

    public class BalanceDto
    {
        public string Code { get; set; }

        /// <summary>Initial value.</summary>
        public decimal Amount { get; set; }

        public string AmountText { get; set; }

        public decimal RemainingAmount { get; set; }

        public string RemainingAmountText { get; set; }
    }

    /// <summary>Balance of an activated gift card. 404 when balance checks are off; 422 codes: gift-card-not-found, gift-card-inactive.</summary>
    [HttpPost("balance")]
    [EnableRateLimiting(RateLimits.GiftCards)]
    [ProducesResponseType(typeof(BalanceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Balance(BalanceRequest request)
    {
        if (!_giftCards.Settings.AllowCheckBalance)
        {
            return NotFound();
        }

        var result = await _giftCards.CheckBalance(request.Code);
        if (!result.Success)
        {
            return Failure(result.Error, result.Error == "gift-card-inactive" ? "This gift card is not activated yet." : "The gift card code is not valid.");
        }

        var balance = result.Value;
        return Ok(new BalanceDto
        {
            Code = balance.Code,
            Amount = balance.Amount,
            AmountText = _currencyService.FormatCurrency(balance.Amount),
            RemainingAmount = balance.RemainingAmount,
            RemainingAmountText = _currencyService.FormatCurrency(balance.RemainingAmount)
        });
    }
}
