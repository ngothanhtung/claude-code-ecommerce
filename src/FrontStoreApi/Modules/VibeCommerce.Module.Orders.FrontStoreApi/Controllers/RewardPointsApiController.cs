using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStoreApi.Controllers;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Pricing.Services;

namespace VibeCommerce.Module.Orders.FrontStoreApi.Controllers;

/// <summary>The signed-in shopper's reward points.</summary>
[Authorize]
[Route(Prefix + "/me/reward-points")]
public class RewardPointsApiController(IRewardPointsService rewardPoints, IWorkContext workContext, ICurrencyService currencyService) : StoreApiControllerBase
{
    private readonly IRewardPointsService _rewardPoints = rewardPoints;
    private readonly IWorkContext _workContext = workContext;
    private readonly ICurrencyService _currencyService = currencyService;

    public class RewardPointsDto
    {
        /// <summary>Points usable now and their value.</summary>
        public int Balance { get; set; }

        public decimal BalanceAmount { get; set; }

        public string BalanceAmountText { get; set; }

        /// <summary>Points earned but not active yet (activation delay).</summary>
        public int Pending { get; set; }

        /// <summary>Points expiring first and when.</summary>
        public int ExpiringPoints { get; set; }

        public DateTimeOffset? NextExpiry { get; set; }

        /// <summary>Value of one point.</summary>
        public decimal ExchangeRate { get; set; }

        public string ExchangeRateText { get; set; }

        public int MinimumPointsToUse { get; set; }

        public IList<RewardPointsEntryDto> Items { get; set; } = [];

        public int Page { get; set; }

        public int PageSize { get; set; }

        public int Total { get; set; }
    }

    public class RewardPointsEntryDto
    {
        public long Id { get; set; }

        public DateTimeOffset CreatedOn { get; set; }

        /// <summary>Added (positive) or taken off (negative).</summary>
        public int Points { get; set; }

        /// <summary>Registration, Purchase, Redeemed, Admin, PurchaseReversed, RedeemedReturned, Expired.</summary>
        public string Type { get; set; }

        public string Message { get; set; }

        public long? OrderId { get; set; }

        /// <summary>Positive entries: points still available.</summary>
        public int? RemainingPoints { get; set; }

        /// <summary>Positive entries: pending, active, used or expired.</summary>
        public string State { get; set; }

        public DateTimeOffset ActivatedOn { get; set; }

        public DateTimeOffset? EndOn { get; set; }
    }

    /// <summary>Balance and history, newest first. 404 when the store has no reward points program.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(RewardPointsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get([FromQuery] int page = 1, [FromQuery] int? pageSize = null)
    {
        var settings = _rewardPoints.Settings;
        if (!settings.Enabled)
        {
            return NotFound();
        }

        var user = await _workContext.GetCurrentUser();
        var history = await _rewardPoints.GetHistory(user.Id, page, pageSize ?? settings.PageSize);
        var balance = await _rewardPoints.GetBalance(user.Id);
        var amount = settings.ToAmount(balance.Balance);
        return Ok(new RewardPointsDto
        {
            Balance = balance.Balance,
            BalanceAmount = amount,
            BalanceAmountText = _currencyService.FormatCurrency(amount),
            Pending = balance.Pending,
            ExpiringPoints = balance.ExpiringPoints,
            NextExpiry = balance.NextExpiry,
            ExchangeRate = settings.ExchangeRate,
            ExchangeRateText = _currencyService.FormatCurrency(settings.ExchangeRate),
            MinimumPointsToUse = settings.MinimumPointsToUse,
            Page = history.Page,
            PageSize = history.PageSize,
            Total = history.TotalCount,
            Items = [.. history.Items.Select(x => new RewardPointsEntryDto
            {
                Id = x.Id,
                CreatedOn = x.CreatedOn,
                Points = x.Points,
                Type = x.Type.ToString(),
                Message = x.Message,
                OrderId = x.OrderId,
                RemainingPoints = x.RemainingPoints,
                State = x.State,
                ActivatedOn = x.ActivatedOn,
                EndOn = x.EndOn
            })]
        });
    }
}
