using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Pricing.Models;

namespace VibeCommerce.Module.Pricing.Services;

public class RewardPointsService(
    IRepository<RewardPointsHistory> historyRepository,
    IRepository<User> userRepository,
    IConfiguration configuration) : IRewardPointsService
{
    /// <summary>Id of the "guest" role (seeded).</summary>
    private const long GuestRoleId = 3;

    private readonly IRepository<RewardPointsHistory> _historyRepository = historyRepository;
    private readonly IRepository<User> _userRepository = userRepository;
    private readonly IConfiguration _configuration = configuration;

    public RewardPointsSettings Settings => RewardPointsSettings.Read(_configuration);

    public Task<bool> IsRegistered(long customerId) =>
        _userRepository.Query().AnyAsync(x => x.Id == customerId && !x.IsDeleted && x.Roles.Any(r => r.RoleId != GuestRoleId));

    public async Task<RewardPointsBalance> GetBalance(long customerId)
    {
        var now = DateTimeOffset.UtcNow;
        var open = await _historyRepository.Query()
            .Where(x => x.CustomerId == customerId && x.RemainingPoints > 0 && (x.EndOn == null || x.EndOn > now))
            .Select(x => new { x.RemainingPoints, x.ActivatedOn, x.EndOn })
            .ToListAsync();
        var active = open.Where(x => x.ActivatedOn <= now).ToList();
        var nextExpiry = active.Where(x => x.EndOn.HasValue).Min(x => x.EndOn);
        return new RewardPointsBalance(
            active.Sum(x => x.RemainingPoints),
            open.Where(x => x.ActivatedOn > now).Sum(x => x.RemainingPoints),
            nextExpiry == null ? 0 : active.Where(x => x.EndOn == nextExpiry).Sum(x => x.RemainingPoints),
            nextExpiry);
    }

    public async Task<RewardPointsHistoryPage> GetHistory(long customerId, int page, int pageSize)
    {
        await ExpirePoints(customerId);
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = _historyRepository.Query().Where(x => x.CustomerId == customerId);
        var total = await query.CountAsync();
        var now = DateTimeOffset.UtcNow;
        var rows = await query
            .OrderByDescending(x => x.CreatedOn).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new
            {
                x.Id, x.Points, x.RemainingPoints, x.UsedAmount, x.Type, x.Message, x.OrderId, x.CreatedOn, x.ActivatedOn, x.EndOn,
                CreatedByName = x.CreatedBy == null ? null : x.CreatedBy.FullName
            })
            .ToListAsync();
        var items = rows.Select(x => new RewardPointsHistoryItem(
            x.Id, x.Points, x.Points > 0 ? x.RemainingPoints : null, x.UsedAmount, x.Type, x.Message, x.OrderId,
            x.CreatedOn, x.ActivatedOn, x.EndOn, StateOf(x.Points, x.RemainingPoints, x.ActivatedOn, x.EndOn, now), x.CreatedByName)).ToList();
        return new RewardPointsHistoryPage(items, page, pageSize, total);
    }

    private static string StateOf(int points, int remaining, DateTimeOffset activatedOn, DateTimeOffset? endOn, DateTimeOffset now)
    {
        if (points <= 0)
        {
            return null;
        }

        if (remaining <= 0)
        {
            return endOn.HasValue && endOn <= now ? "expired" : "used";
        }

        return endOn.HasValue && endOn <= now ? "expired" : activatedOn > now ? "pending" : "active";
    }

    public async Task<RewardPointsHistory> Add(long customerId, int points, RewardPointsType type, int validityDays, bool activateNow,
        long? orderId = null, decimal? amount = null, string message = null, long? createdById = null)
    {
        if (points <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(points), "Points to add must be positive.");
        }

        var now = DateTimeOffset.UtcNow;
        var activatedOn = activateNow ? now : Settings.ActivationDate(now);
        var entry = new RewardPointsHistory
        {
            CustomerId = customerId,
            Points = points,
            RemainingPoints = points,
            Type = type,
            OrderId = orderId,
            UsedAmount = amount,
            Message = Trim(message),
            CreatedById = createdById,
            CreatedOn = now,
            ActivatedOn = activatedOn,
            EndOn = validityDays > 0 ? activatedOn.AddDays(validityDays) : null
        };
        _historyRepository.Add(entry);
        await _historyRepository.SaveChangesAsync();
        return entry;
    }

    public async Task<Result> Redeem(long customerId, int points, decimal amount, long orderId)
    {
        if (points <= 0)
        {
            return Result.Ok();
        }

        await ExpirePoints(customerId);
        var taken = await Consume(customerId, points, null);
        if (taken < points)
        {
            return Result.Fail("Số điểm thưởng không còn đủ cho đơn hàng này.");
        }

        _historyRepository.Add(new RewardPointsHistory { CustomerId = customerId, Points = -points, UsedAmount = amount, Type = RewardPointsType.Redeemed, OrderId = orderId });
        try
        {
            await _historyRepository.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Another order spent some of these points at the same time.
            return Result.Fail("Số điểm thưởng không còn đủ cho đơn hàng này.");
        }

        return Result.Ok();
    }

    public async Task<Result> Subtract(long customerId, int points, string message, long? createdById)
    {
        if (points <= 0)
        {
            return Result.Fail("Số điểm phải lớn hơn 0.");
        }

        await ExpirePoints(customerId);
        var balance = await GetBalance(customerId);
        if (balance.Balance < points)
        {
            return Result.Fail($"Khách hàng chỉ còn {balance.Balance} điểm dùng được.");
        }

        await Consume(customerId, points, null);
        _historyRepository.Add(new RewardPointsHistory { CustomerId = customerId, Points = -points, Type = RewardPointsType.Admin, Message = Trim(message), CreatedById = createdById });
        await _historyRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<int> AwardForOrder(long customerId, long orderId, decimal amountPaid)
    {
        var settings = Settings;
        var points = settings.PointsForPurchase(amountPaid);
        if (points <= 0
            || await _historyRepository.Query().AnyAsync(x => x.OrderId == orderId && x.Type == RewardPointsType.Purchase)
            || !await IsRegistered(customerId))
        {
            return 0;
        }

        await Add(customerId, points, RewardPointsType.Purchase, settings.PurchasesPointsValidityDays, activateNow: false, orderId: orderId);
        return points;
    }

    public async Task ReverseOrder(long customerId, long orderId)
    {
        var entries = await _historyRepository.Query().Where(x => x.OrderId == orderId && x.CustomerId == customerId).ToListAsync();
        var earned = entries.FirstOrDefault(x => x.Type == RewardPointsType.Purchase);
        if (earned != null && !entries.Any(x => x.Type == RewardPointsType.PurchaseReversed))
        {
            await ExpirePoints(customerId);
            // The order's own points first (also when not active yet), then other points for what was already spent.
            var taken = Math.Min(earned.RemainingPoints, earned.Points);
            earned.RemainingPoints -= taken;
            if (taken < earned.Points)
            {
                taken += await Consume(customerId, earned.Points - taken, earned.Id);
            }

            _historyRepository.Add(new RewardPointsHistory { CustomerId = customerId, Points = -taken, Type = RewardPointsType.PurchaseReversed, OrderId = orderId });
            await _historyRepository.SaveChangesAsync();
        }

        var spent = entries.FirstOrDefault(x => x.Type == RewardPointsType.Redeemed);
        if (spent != null && !entries.Any(x => x.Type == RewardPointsType.RedeemedReturned))
        {
            await Add(customerId, -spent.Points, RewardPointsType.RedeemedReturned, 0, activateNow: true, orderId: orderId, amount: spent.UsedAmount);
        }
    }

    public async Task<OrderRewardPoints> ForOrder(long orderId)
    {
        var entries = await _historyRepository.Query().Where(x => x.OrderId == orderId)
            .Select(x => new { x.Type, x.Points, x.UsedAmount, x.ActivatedOn }).ToListAsync();
        var spent = entries.FirstOrDefault(x => x.Type == RewardPointsType.Redeemed);
        var earned = entries.FirstOrDefault(x => x.Type == RewardPointsType.Purchase);
        return new OrderRewardPoints(
            spent == null ? 0 : -spent.Points,
            spent?.UsedAmount ?? 0,
            earned?.Points ?? 0,
            entries.Any(x => x.Type == RewardPointsType.PurchaseReversed),
            entries.Any(x => x.Type == RewardPointsType.RedeemedReturned),
            earned?.ActivatedOn);
    }

    public async Task ExpirePoints(long customerId)
    {
        var now = DateTimeOffset.UtcNow;
        var expired = await _historyRepository.Query()
            .Where(x => x.CustomerId == customerId && x.RemainingPoints > 0 && x.EndOn != null && x.EndOn <= now)
            .ToListAsync();
        if (expired.Count == 0)
        {
            return;
        }

        foreach (var entry in expired)
        {
            _historyRepository.Add(new RewardPointsHistory
            {
                CustomerId = customerId,
                Points = -entry.RemainingPoints,
                Type = RewardPointsType.Expired,
                OrderId = entry.OrderId,
                CreatedOn = entry.EndOn.Value,
                ActivatedOn = entry.EndOn.Value
            });
            entry.RemainingPoints = 0;
        }

        await _historyRepository.SaveChangesAsync();
    }

    /// <summary>Takes up to <paramref name="points"/> from the active entries, soonest end date first; returns how many.</summary>
    private async Task<int> Consume(long customerId, int points, long? exceptId)
    {
        var now = DateTimeOffset.UtcNow;
        var open = await _historyRepository.Query()
            .Where(x => x.CustomerId == customerId && x.RemainingPoints > 0 && x.ActivatedOn <= now && (x.EndOn == null || x.EndOn > now) && x.Id != exceptId)
            .OrderBy(x => x.EndOn == null).ThenBy(x => x.EndOn).ThenBy(x => x.CreatedOn).ThenBy(x => x.Id)
            .ToListAsync();
        var taken = 0;
        foreach (var entry in open)
        {
            if (taken >= points)
            {
                break;
            }

            var take = Math.Min(entry.RemainingPoints, points - taken);
            entry.RemainingPoints -= take;
            taken += take;
        }

        return taken;
    }

    private static string Trim(string message)
    {
        var text = message?.Trim();
        return string.IsNullOrEmpty(text) ? null : text.Length > 1000 ? text[..1000] : text;
    }
}
