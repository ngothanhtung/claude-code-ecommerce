using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Pricing.Services;

namespace VibeCommerce.Module.Orders.FrontStoreWeb.Controllers;

/// <summary>The shopper's reward points: balance and history.</summary>
[Area("Orders")]
[Authorize]
public class RewardPointsController(IRewardPointsService rewardPoints, IWorkContext workContext, ICurrencyService currencyService) : Controller
{
    private readonly IRewardPointsService _rewardPoints = rewardPoints;
    private readonly IWorkContext _workContext = workContext;
    private readonly ICurrencyService _currencyService = currencyService;

    [HttpGet("user/reward-points")]
    public async Task<IActionResult> Index(int page = 1)
    {
        var settings = _rewardPoints.Settings;
        if (!settings.Enabled)
        {
            return NotFound();
        }

        var user = await _workContext.GetCurrentUser();
        var history = await _rewardPoints.GetHistory(user.Id, page, settings.PageSize);
        var balance = await _rewardPoints.GetBalance(user.Id);
        return View(new RewardPointsPageVm
        {
            Balance = balance,
            BalanceAmountString = _currencyService.FormatCurrency(settings.ToAmount(balance.Balance)),
            ExchangeRateString = _currencyService.FormatCurrency(settings.ExchangeRate),
            MinimumPointsToUse = settings.MinimumPointsToUse,
            History = history
        });
    }
}
