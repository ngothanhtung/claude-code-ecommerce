using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Localization;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Pricing.Services;

namespace VibeCommerce.Module.Orders.FrontStoreWeb.Controllers;

/// <summary>
/// Gift card balance lookup (setting GiftCards.AllowCheckBalance). Limited per client IP (<see cref="MaxChecks"/> per
/// <see cref="Window"/>) so codes cannot be guessed by trying many.
/// </summary>
[Area("Orders")]
[ApiExplorerSettings(IgnoreApi = true)]
public class GiftCardController(IGiftCardService giftCards, ICurrencyService currencyService, IMemoryCache cache, IStringLocalizerFactory localizerFactory) : Controller
{
    public const int MaxChecks = 10;

    public static readonly TimeSpan Window = TimeSpan.FromMinutes(10);

    private readonly IGiftCardService _giftCards = giftCards;
    private readonly ICurrencyService _currencyService = currencyService;
    private readonly IMemoryCache _cache = cache;
    private readonly IStringLocalizer _localizer = localizerFactory.Create(null);

    [HttpGet("gift-card-balance")]
    public IActionResult Balance() => _giftCards.Settings.AllowCheckBalance ? View(new GiftCardBalanceVm()) : NotFound();

    [HttpPost("gift-card-balance")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Balance(GiftCardBalanceVm model)
    {
        if (!_giftCards.Settings.AllowCheckBalance)
        {
            return NotFound();
        }

        var key = $"gift-card-balance:{HttpContext.Connection.RemoteIpAddress}";
        var attempts = _cache.GetOrCreate(key, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = Window;
            return new Attempts();
        });
        if (++attempts.Count > MaxChecks)
        {
            model.Error = _localizer["Too many attempts. Please try again later."].Value;
            return View(model);
        }

        var result = await _giftCards.CheckBalance(model.Code);
        if (!result.Success)
        {
            model.Error = result.Error == "gift-card-inactive"
                ? _localizer["This gift card is not activated yet."].Value
                : _localizer["The gift card code is not valid."].Value;
            return View(model);
        }

        model.Code = result.Value.Code;
        model.AmountString = _currencyService.FormatCurrency(result.Value.Amount);
        model.RemainingAmountString = _currencyService.FormatCurrency(result.Value.RemainingAmount);
        return View(model);
    }

    private sealed class Attempts
    {
        public int Count;
    }
}
