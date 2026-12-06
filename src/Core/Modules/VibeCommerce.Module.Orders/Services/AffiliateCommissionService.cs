using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Orders.Services;

/// <summary>Error codes of the affiliate program (shopper pages, Store API 422 codes); <see cref="IAffiliateProgramService.Describe"/> words them.</summary>
public static class AffiliateErrors
{
    public const string ProgramClosed = "affiliate-program-closed";
    public const string AccountRequired = "affiliate-account-required";
    public const string AlreadyApplied = "affiliate-already-applied";
    public const string NotAffiliate = "affiliate-not-found";
    public const string NotActive = "affiliate-not-active";
    public const string NameRequired = "affiliate-name-required";
    public const string PhoneRequired = "affiliate-phone-required";
    public const string ProvinceRequired = "affiliate-province-required";
    public const string LinkNameInvalid = "affiliate-link-name-invalid";
    public const string LinkNameTaken = "affiliate-link-name-taken";
    public const string TermsRequired = "affiliate-terms-required";
    public const string PayoutInfoRequired = "affiliate-payout-info-required";
    public const string PayoutOpen = "affiliate-payout-open";
    public const string PayoutBelowMinimum = "affiliate-payout-minimum";
    public const string NothingToPay = "affiliate-nothing-to-pay";
    public const string ShortLinkUrlInvalid = "affiliate-short-link-url-invalid";
    public const string ShortLinkLimit = "affiliate-short-link-limit";
}

/// <summary>An affiliate's commissions by state.</summary>
public sealed record AffiliateBalance(decimal Pending, decimal Available, decimal InPayout, decimal Paid);

/// <summary>
/// Commissions follow their order: created when a tagged top-level order is placed (a percent per line, see
/// <see cref="IAffiliateRateResolver"/>; optionally only the customer's first order), recomputed when items are returned,
/// canceled when the order is canceled, refunded or its payment failed (reopened if it goes on), approved once the order is
/// complete and the hold period is over. Payouts gather the approved commissions; the store transfers the money and records
/// it. Changes after the payout become adjustments settled in the next payout (setting Affiliates.ClawbackAfterPayout).
/// </summary>
public interface IAffiliateCommissionService
{
    AffiliateSettings Settings { get; }

    /// <summary>Brings the order's commission in line with the order (<paramref name="orderPlaced"/>: may create it).</summary>
    Task SyncOrder(long orderId, bool orderPlaced = false);

    /// <summary>Approves the pending commissions whose hold period is over.</summary>
    Task ApproveDue();

    Task<AffiliateBalance> GetBalance(long affiliateId);

    /// <summary>Approves a pending commission now (store).</summary>
    Task<Result> Approve(long commissionId);

    /// <summary>Cancels a commission that is not paid (an adjustment: waives it); order changes no longer reopen it (store).</summary>
    Task<Result> Reject(long commissionId, string note);

    /// <summary>Undoes <see cref="Reject"/>: the commission follows its order again (store).</summary>
    Task<Result> Restore(long commissionId);

    /// <summary>Sets the amount of a commission that is not paid; returns no longer recompute it (store).</summary>
    Task<Result> Adjust(long commissionId, decimal amount, string note);

    /// <summary>A payout of every available commission and adjustment; the affiliate must have bank details and no open payout.
    /// <paramref name="byStore"/> skips the minimum payout.</summary>
    Task<Result<long>> CreatePayout(long affiliateId, bool byStore);

    Task<Result> MarkPayoutProcessing(long payoutId);

    Task<Result> MarkPayoutPaid(long payoutId, string transactionReference, string note);

    /// <summary>Refuses an open payout; its commissions are available again.</summary>
    Task<Result> RejectPayout(long payoutId, string note);
}

public class AffiliateCommissionService(
    IRepository<AffiliateCommission> commissionRepository,
    IRepository<AffiliatePayout> payoutRepository,
    IRepository<Order> orderRepository,
    IRepository<ReturnRequest> returnRequestRepository,
    IRepository<Affiliate> affiliateRepository,
    IAffiliateRateResolver rates,
    IAffiliateTierService tiers,
    IAffiliateEmailService emails,
    IConfiguration configuration) : IAffiliateCommissionService
{
    /// <summary>Orders that bring no money.</summary>
    public static readonly OrderStatus[] LostStatuses = [OrderStatus.Canceled, OrderStatus.Refunded, OrderStatus.PaymentFailed];

    private static readonly ReturnRequestStatus[] ClosedReturnStatuses = [ReturnRequestStatus.RequestRejected, ReturnRequestStatus.Cancelled];
    private static readonly AffiliatePayoutStatus[] OpenPayoutStatuses = [AffiliatePayoutStatus.Requested, AffiliatePayoutStatus.Processing];

    private readonly IRepository<AffiliateCommission> _commissionRepository = commissionRepository;
    private readonly IRepository<AffiliatePayout> _payoutRepository = payoutRepository;
    private readonly IRepository<Order> _orderRepository = orderRepository;
    private readonly IRepository<ReturnRequest> _returnRequestRepository = returnRequestRepository;
    private readonly IRepository<Affiliate> _affiliateRepository = affiliateRepository;
    private readonly IAffiliateRateResolver _rates = rates;
    private readonly IAffiliateTierService _tiers = tiers;
    private readonly IAffiliateEmailService _emails = emails;
    private readonly IConfiguration _configuration = configuration;

    public AffiliateSettings Settings => AffiliateSettings.Read(_configuration);

    private int CurrencyDecimals => Math.Clamp(_configuration.GetValue("Global.CurrencyDecimalPlace", 0), 0, 4);

    public static bool IsComplete(OrderStatus status) => status is OrderStatus.Complete or OrderStatus.Closed;

    /// <summary>
    /// The goods of each order line a commission is computed on: the line at its price less its own discounts, then less its
    /// share of the order-level discount (spread over the lines by value), without gift card lines and the returned units.
    /// </summary>
    public static IReadOnlyDictionary<long, decimal> LineBases(Order order, IReadOnlyDictionary<long, int> returnedUnits)
    {
        static decimal Net(OrderItem item) => Math.Max(0, item.ProductPrice * item.Quantity - item.DiscountAmount);

        var result = new Dictionary<long, decimal>();
        var linesNet = order.OrderItems.Sum(Net);
        var orderLevelDiscount = Math.Max(0, order.DiscountAmount - order.OrderItems.Sum(x => x.DiscountAmount));
        var factor = linesNet <= 0 ? 0 : Math.Max(0, linesNet - orderLevelDiscount) / linesNet;
        foreach (var item in order.OrderItems.Where(x => x.Quantity > 0 && x.Product?.IsGiftCard != true))
        {
            var returned = returnedUnits != null && returnedUnits.TryGetValue(item.Id, out var units) ? Math.Clamp(units, 0, item.Quantity) : 0;
            result[item.Id] = Math.Round(Net(item) * factor * (item.Quantity - returned) / item.Quantity, 2);
        }

        return result;
    }

    /// <summary>The goods a commission is computed on (sum of <see cref="LineBases"/>).</summary>
    public static decimal CommissionBase(Order order, IReadOnlyDictionary<long, int> returnedUnits) =>
        Math.Round(LineBases(order, returnedUnits).Values.Sum(), 2);

    public static decimal CommissionAmount(decimal baseAmount, decimal rate, int decimals) =>
        Math.Max(0, Math.Round(baseAmount * rate / 100, decimals, MidpointRounding.AwayFromZero));

    private static decimal LineAmount(decimal baseAmount, decimal rate) => Math.Round(baseAmount * rate / 100, 2);

    private static decimal OverallRate(decimal baseAmount, decimal amount, decimal fallback) =>
        baseAmount > 0 ? Math.Min(100, Math.Round(amount * 100 / baseAmount, 2)) : fallback;

    /// <summary>What the commission should be now: base, amount and the base of each line (percents stay as fixed).</summary>
    private (decimal Base, decimal Amount, IReadOnlyDictionary<long, decimal> Lines) Desired(AffiliateCommission commission, Order order,
        IReadOnlyDictionary<long, int> returnedUnits)
    {
        var bases = LineBases(order, returnedUnits);
        if (commission.Items.Count == 0)
        {
            // Made before per-line percents: one percent for the whole order.
            var total = Math.Round(bases.Values.Sum(), 2);
            return (total, CommissionAmount(total, commission.Rate, CurrencyDecimals), bases);
        }

        var baseAmount = commission.Items.Sum(x => bases.GetValueOrDefault(x.OrderItemId));
        var amount = commission.Items.Sum(x => LineAmount(bases.GetValueOrDefault(x.OrderItemId), x.Rate));
        return (Math.Round(baseAmount, 2), Math.Max(0, Math.Round(amount, CurrencyDecimals, MidpointRounding.AwayFromZero)), bases);
    }

    private static void ApplyLines(AffiliateCommission commission, IReadOnlyDictionary<long, decimal> lines)
    {
        foreach (var item in commission.Items)
        {
            item.BaseAmount = lines.GetValueOrDefault(item.OrderItemId);
            item.Amount = LineAmount(item.BaseAmount, item.Rate);
        }
    }

    public async Task SyncOrder(long orderId, bool orderPlaced = false)
    {
        var order = await _orderRepository.Query()
            .Include(x => x.OrderItems).ThenInclude(x => x.Product)
            .FirstOrDefaultAsync(x => x.Id == orderId);
        if (order == null || order.ParentId != null)
        {
            return;
        }

        var settings = Settings;
        var now = DateTimeOffset.UtcNow;
        var commission = await _commissionRepository.Query().Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.OrderId == orderId && x.Kind == AffiliateCommissionKind.Commission);
        if (commission == null)
        {
            if (orderPlaced && order.AffiliateId != null)
            {
                await Create(order, settings);
            }

            return;
        }

        var payoutIds = new HashSet<long>();
        if (commission.Status == AffiliateCommissionStatus.Paid)
        {
            await SyncAdjustment(commission, order, settings, now, payoutIds);
        }
        else
        {
            if (commission.PayoutId != null)
            {
                payoutIds.Add(commission.PayoutId.Value);
            }

            if (LostStatuses.Contains(order.OrderStatus))
            {
                Cancel(commission, now);
            }
            else
            {
                if (commission.Status == AffiliateCommissionStatus.Canceled && !commission.IsRejectedByStore)
                {
                    commission.Status = AffiliateCommissionStatus.Pending;
                    commission.EligibleOn = null;
                    commission.ApprovedOn = null;
                }

                if (commission.Status != AffiliateCommissionStatus.Canceled)
                {
                    if (!commission.IsAmountAdjusted)
                    {
                        var desired = Desired(commission, order, await ReturnedUnits(orderId));
                        ApplyLines(commission, desired.Lines);
                        commission.BaseAmount = desired.Base;
                        commission.Amount = desired.Amount;
                        if (commission.Items.Count > 0)
                        {
                            commission.Rate = OverallRate(desired.Base, desired.Amount, commission.Rate);
                        }
                    }

                    if (commission.Amount <= 0)
                    {
                        Cancel(commission, now);
                    }
                    else if (commission.Status == AffiliateCommissionStatus.Pending)
                    {
                        commission.EligibleOn = IsComplete(order.OrderStatus) ? commission.EligibleOn ?? now.AddDays(settings.HoldDays) : null;
                        ApproveIfDue(commission, now);
                    }
                }
            }

            commission.LatestUpdatedOn = now;
        }

        await _commissionRepository.SaveChangesAsync();
        foreach (var payoutId in payoutIds)
        {
            await RefreshPayoutAmount(payoutId);
        }

        await _tiers.Refresh(commission.AffiliateId);
    }

    /// <summary>
    /// After the commission was paid: keeps one open adjustment equal to what the order should earn now less what was
    /// already settled (commission + paid adjustments); none when they match, the clawback is off or the store waived it.
    /// </summary>
    private async Task SyncAdjustment(AffiliateCommission commission, Order order, AffiliateSettings settings, DateTimeOffset now, HashSet<long> payoutIds)
    {
        if (!settings.ClawbackAfterPayout)
        {
            return;
        }

        var adjustments = await _commissionRepository.Query()
            .Where(x => x.OrderId == order.Id && x.Kind == AffiliateCommissionKind.Adjustment)
            .ToListAsync();
        if (adjustments.Any(x => x.IsRejectedByStore))
        {
            return;
        }

        decimal desiredBase, desiredAmount;
        if (LostStatuses.Contains(order.OrderStatus))
        {
            (desiredBase, desiredAmount) = (0, 0);
        }
        else if (commission.IsAmountAdjusted)
        {
            (desiredBase, desiredAmount) = (commission.BaseAmount, commission.Amount);
        }
        else
        {
            var desired = Desired(commission, order, await ReturnedUnits(order.Id));
            (desiredBase, desiredAmount) = (desired.Base, desired.Amount);
        }

        var settled = adjustments.Where(x => x.Status == AffiliateCommissionStatus.Paid).ToList();
        var difference = desiredAmount - commission.Amount - settled.Sum(x => x.Amount);
        var baseDifference = desiredBase - commission.BaseAmount - settled.Sum(x => x.BaseAmount);
        var open = adjustments.FirstOrDefault(x => x.Status == AffiliateCommissionStatus.Approved);
        if (open?.PayoutId != null)
        {
            payoutIds.Add(open.PayoutId.Value);
        }

        if (difference == 0)
        {
            if (open != null)
            {
                _commissionRepository.Remove(open);
            }

            return;
        }

        if (open == null)
        {
            open = new AffiliateCommission
            {
                Kind = AffiliateCommissionKind.Adjustment,
                AffiliateId = commission.AffiliateId,
                OrderId = commission.OrderId,
                CustomerId = commission.CustomerId,
                Rate = commission.Rate,
                Status = AffiliateCommissionStatus.Approved,
                ApprovedOn = now
            };
            _commissionRepository.Add(open);
        }

        open.Amount = difference;
        open.BaseAmount = baseDifference;
        open.LatestUpdatedOn = now;
    }

    private async Task Create(Order order, AffiliateSettings settings)
    {
        var affiliate = await _affiliateRepository.Query().Include(x => x.Tier).AsNoTracking().FirstOrDefaultAsync(x => x.Id == order.AffiliateId);
        if (affiliate == null || affiliate.IsDeleted || affiliate.Status != AffiliateStatus.Active || affiliate.UserId == order.CustomerId)
        {
            return;
        }

        if (settings.FirstOrderOnly && await _orderRepository.Query().AnyAsync(x => x.CustomerId == order.CustomerId && x.ParentId == null
            && x.Id != order.Id && x.CreatedOn <= order.CreatedOn && !LostStatuses.Contains(x.OrderStatus)))
        {
            return;
        }

        var baseRate = _rates.BaseRate(affiliate, settings);
        var bases = LineBases(order, null);
        var lines = order.OrderItems.Where(x => bases.ContainsKey(x.Id)).ToList();
        var rates = await _rates.Resolve([.. lines.Select(x => x.ProductId)], baseRate);
        var items = lines.Select(line =>
        {
            var rate = rates.GetValueOrDefault(line.ProductId) ?? baseRate;
            var lineBase = bases[line.Id];
            return new AffiliateCommissionItem
            {
                OrderItemId = line.Id,
                ProductId = line.ProductId,
                ProductName = Truncate(line.Product?.Name, 450),
                Quantity = line.Quantity,
                BaseAmount = lineBase,
                Rate = rate.Rate,
                Amount = LineAmount(lineBase, rate.Rate),
                RateSource = rate.Source,
                RateSourceName = Truncate(rate.SourceName, 450)
            };
        }).ToList();
        var baseAmount = Math.Round(items.Sum(x => x.BaseAmount), 2);
        var amount = Math.Max(0, Math.Round(items.Sum(x => x.Amount), CurrencyDecimals, MidpointRounding.AwayFromZero));
        if (amount <= 0)
        {
            return;
        }

        _commissionRepository.Add(new AffiliateCommission
        {
            AffiliateId = affiliate.Id,
            OrderId = order.Id,
            CustomerId = order.CustomerId,
            BaseAmount = baseAmount,
            Rate = OverallRate(baseAmount, amount, baseRate.Rate),
            Amount = amount,
            Items = items
        });
        await _commissionRepository.SaveChangesAsync();
    }

    private static void Cancel(AffiliateCommission commission, DateTimeOffset now)
    {
        commission.Status = AffiliateCommissionStatus.Canceled;
        commission.EligibleOn = null;
        commission.ApprovedOn = null;
        commission.PayoutId = null;
        commission.LatestUpdatedOn = now;
    }

    private static void ApproveIfDue(AffiliateCommission commission, DateTimeOffset now)
    {
        if (commission.Status == AffiliateCommissionStatus.Pending && commission.EligibleOn <= now)
        {
            commission.Status = AffiliateCommissionStatus.Approved;
            commission.ApprovedOn = now;
        }
    }

    private async Task<Dictionary<long, int>> ReturnedUnits(long orderId) =>
        await _returnRequestRepository.Query()
            .Where(x => x.OrderId == orderId && !ClosedReturnStatuses.Contains(x.Status))
            .GroupBy(x => x.OrderItemId)
            .Select(g => new { g.Key, Units = g.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.Key, x => x.Units);

    public async Task ApproveDue()
    {
        var now = DateTimeOffset.UtcNow;
        var due = await _commissionRepository.Query()
            .Where(x => x.Status == AffiliateCommissionStatus.Pending && x.EligibleOn <= now
                && (x.Order.OrderStatus == OrderStatus.Complete || x.Order.OrderStatus == OrderStatus.Closed))
            .ToListAsync();
        if (due.Count == 0)
        {
            return;
        }

        foreach (var commission in due)
        {
            ApproveIfDue(commission, now);
            commission.LatestUpdatedOn = now;
        }

        await _commissionRepository.SaveChangesAsync();
        foreach (var affiliateId in due.Select(x => x.AffiliateId).Distinct())
        {
            await _tiers.Refresh(affiliateId);
        }
    }

    public async Task<AffiliateBalance> GetBalance(long affiliateId)
    {
        await ApproveDue();
        var sums = await _commissionRepository.Query()
            .Where(x => x.AffiliateId == affiliateId && x.Status != AffiliateCommissionStatus.Canceled)
            .GroupBy(x => new { x.Status, Reserved = x.PayoutId != null })
            .Select(g => new { g.Key.Status, g.Key.Reserved, Amount = g.Sum(x => x.Amount) })
            .ToListAsync();
        decimal Sum(Func<AffiliateCommissionStatus, bool, bool> match) => sums.Where(x => match(x.Status, x.Reserved)).Sum(x => x.Amount);
        return new AffiliateBalance(
            Sum((s, _) => s == AffiliateCommissionStatus.Pending),
            Sum((s, r) => s == AffiliateCommissionStatus.Approved && !r),
            Sum((s, r) => s == AffiliateCommissionStatus.Approved && r),
            Sum((s, _) => s == AffiliateCommissionStatus.Paid));
    }

    public async Task<Result> Approve(long commissionId)
    {
        var commission = await _commissionRepository.Query().FirstOrDefaultAsync(x => x.Id == commissionId);
        if (commission == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (commission.Status != AffiliateCommissionStatus.Pending)
        {
            return Result.Fail("Chỉ duyệt được hoa hồng đang chờ duyệt.");
        }

        var now = DateTimeOffset.UtcNow;
        commission.Status = AffiliateCommissionStatus.Approved;
        commission.ApprovedOn = now;
        commission.LatestUpdatedOn = now;
        await _commissionRepository.SaveChangesAsync();
        await _tiers.Refresh(commission.AffiliateId);
        return Result.Ok();
    }

    public async Task<Result> Reject(long commissionId, string note)
    {
        var commission = await _commissionRepository.Query().FirstOrDefaultAsync(x => x.Id == commissionId);
        if (commission == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (commission.Status == AffiliateCommissionStatus.Paid)
        {
            return Result.Fail("Hoa hồng đã chi trả thì không huỷ được.");
        }

        if (string.IsNullOrWhiteSpace(note))
        {
            return Result.Fail(commission.Kind == AffiliateCommissionKind.Adjustment
                ? "Nhập lý do bỏ qua khoản điều chỉnh (cộng tác viên sẽ thấy lý do này)."
                : "Nhập lý do huỷ hoa hồng (cộng tác viên sẽ thấy lý do này).");
        }

        // Rejecting an adjustment waives it: the order's later changes no longer adjust the paid commission.
        var payoutId = commission.PayoutId;
        var now = DateTimeOffset.UtcNow;
        Cancel(commission, now);
        commission.IsRejectedByStore = true;
        commission.Note = Truncate(note.Trim(), 1000);
        await _commissionRepository.SaveChangesAsync();
        if (payoutId != null)
        {
            await RefreshPayoutAmount(payoutId.Value);
        }

        await _tiers.Refresh(commission.AffiliateId);
        return Result.Ok();
    }

    public async Task<Result> Restore(long commissionId)
    {
        var commission = await _commissionRepository.Query().FirstOrDefaultAsync(x => x.Id == commissionId);
        if (commission == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (!commission.IsRejectedByStore)
        {
            return Result.Fail("Hoa hồng này không bị cửa hàng huỷ.");
        }

        if (commission.Kind == AffiliateCommissionKind.Adjustment)
        {
            // The order's adjustment is computed again from scratch.
            _commissionRepository.Remove(commission);
        }
        else
        {
            commission.IsRejectedByStore = false;
            commission.Note = null;
        }

        await _commissionRepository.SaveChangesAsync();
        await SyncOrder(commission.OrderId);
        return Result.Ok();
    }

    public async Task<Result> Adjust(long commissionId, decimal amount, string note)
    {
        var commission = await _commissionRepository.Query().FirstOrDefaultAsync(x => x.Id == commissionId);
        if (commission == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (commission.Kind == AffiliateCommissionKind.Adjustment)
        {
            return Result.Fail("Khoản điều chỉnh sau chi trả được tính tự động; muốn không tính thì dùng “Bỏ qua khoản này”.");
        }

        if (commission.Status is AffiliateCommissionStatus.Paid or AffiliateCommissionStatus.Canceled)
        {
            return Result.Fail("Chỉ điều chỉnh được hoa hồng đang chờ duyệt hoặc đã duyệt.");
        }

        if (amount <= 0)
        {
            return Result.Fail("Số tiền hoa hồng phải lớn hơn 0; muốn bỏ hoa hồng thì dùng “Huỷ hoa hồng”.");
        }

        if (string.IsNullOrWhiteSpace(note))
        {
            return Result.Fail("Nhập lý do điều chỉnh (cộng tác viên sẽ thấy lý do này).");
        }

        commission.Amount = Math.Round(amount, CurrencyDecimals);
        commission.Rate = OverallRate(commission.BaseAmount, commission.Amount, commission.Rate);
        commission.IsAmountAdjusted = true;
        commission.Note = Truncate(note.Trim(), 1000);
        commission.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _commissionRepository.SaveChangesAsync();
        if (commission.PayoutId != null)
        {
            await RefreshPayoutAmount(commission.PayoutId.Value);
        }

        return Result.Ok();
    }

    public async Task<Result<long>> CreatePayout(long affiliateId, bool byStore)
    {
        var affiliate = await _affiliateRepository.Query().AsNoTracking().FirstOrDefaultAsync(x => x.Id == affiliateId && !x.IsDeleted);
        if (affiliate == null || affiliate.Status is AffiliateStatus.Pending or AffiliateStatus.Rejected)
        {
            return Result.Fail<long>(affiliate == null ? ResultErrors.NotFound : AffiliateErrors.NotActive);
        }

        if (string.IsNullOrWhiteSpace(affiliate.PayoutBankName) || string.IsNullOrWhiteSpace(affiliate.PayoutAccountNumber)
            || string.IsNullOrWhiteSpace(affiliate.PayoutAccountHolder))
        {
            return Result.Fail<long>(AffiliateErrors.PayoutInfoRequired);
        }

        if (await _payoutRepository.Query().AnyAsync(x => x.AffiliateId == affiliateId && OpenPayoutStatuses.Contains(x.Status)))
        {
            return Result.Fail<long>(AffiliateErrors.PayoutOpen);
        }

        await ApproveDue();
        var commissions = await _commissionRepository.Query()
            .Where(x => x.AffiliateId == affiliateId && x.Status == AffiliateCommissionStatus.Approved && x.PayoutId == null)
            .ToListAsync();
        var amount = commissions.Sum(x => x.Amount);
        if (amount <= 0)
        {
            return Result.Fail<long>(AffiliateErrors.NothingToPay);
        }

        if (!byStore && amount < Settings.MinimumPayout)
        {
            return Result.Fail<long>(AffiliateErrors.PayoutBelowMinimum);
        }

        var payout = new AffiliatePayout
        {
            AffiliateId = affiliateId,
            Amount = amount,
            BankName = affiliate.PayoutBankName,
            AccountNumber = affiliate.PayoutAccountNumber,
            AccountHolder = affiliate.PayoutAccountHolder,
            CreatedByStore = byStore
        };
        using var transaction = _payoutRepository.BeginTransaction();
        _payoutRepository.Add(payout);
        await _payoutRepository.SaveChangesAsync();
        foreach (var commission in commissions)
        {
            commission.PayoutId = payout.Id;
            commission.LatestUpdatedOn = payout.CreatedOn;
        }

        await _commissionRepository.SaveChangesAsync();
        transaction.Commit();
        return Result.Ok(payout.Id);
    }

    public async Task<Result> MarkPayoutProcessing(long payoutId)
    {
        var payout = await _payoutRepository.Query().FirstOrDefaultAsync(x => x.Id == payoutId);
        if (payout == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (payout.Status != AffiliatePayoutStatus.Requested)
        {
            return Result.Fail("Chỉ chuyển sang “Đang xử lý” được yêu cầu đang chờ duyệt.");
        }

        payout.Status = AffiliatePayoutStatus.Processing;
        payout.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _payoutRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> MarkPayoutPaid(long payoutId, string transactionReference, string note)
    {
        var payout = await _payoutRepository.Query().Include(x => x.Commissions).FirstOrDefaultAsync(x => x.Id == payoutId);
        if (payout == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (!OpenPayoutStatuses.Contains(payout.Status))
        {
            return Result.Fail("Yêu cầu chi trả này đã được xử lý.");
        }

        if (payout.Commissions.Count == 0 || payout.Amount <= 0)
        {
            return Result.Fail("Yêu cầu không còn hoa hồng nào để chi trả, hãy từ chối nó.");
        }

        var now = DateTimeOffset.UtcNow;
        payout.Status = AffiliatePayoutStatus.Paid;
        payout.PaidOn = now;
        payout.TransactionReference = Truncate(transactionReference?.Trim(), 450);
        payout.Note = Truncate(note?.Trim(), 1000);
        payout.LatestUpdatedOn = now;
        foreach (var commission in payout.Commissions)
        {
            commission.Status = AffiliateCommissionStatus.Paid;
            commission.LatestUpdatedOn = now;
        }

        await _payoutRepository.SaveChangesAsync();
        await _emails.PayoutPaid(payout);
        return Result.Ok();
    }

    public async Task<Result> RejectPayout(long payoutId, string note)
    {
        var payout = await _payoutRepository.Query().Include(x => x.Commissions).FirstOrDefaultAsync(x => x.Id == payoutId);
        if (payout == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (!OpenPayoutStatuses.Contains(payout.Status))
        {
            return Result.Fail("Yêu cầu chi trả này đã được xử lý.");
        }

        if (string.IsNullOrWhiteSpace(note))
        {
            return Result.Fail("Nhập lý do từ chối (cộng tác viên sẽ thấy lý do này).");
        }

        var now = DateTimeOffset.UtcNow;
        payout.Status = AffiliatePayoutStatus.Rejected;
        payout.Note = Truncate(note.Trim(), 1000);
        payout.LatestUpdatedOn = now;
        foreach (var commission in payout.Commissions.ToList())
        {
            commission.PayoutId = null;
            commission.LatestUpdatedOn = now;
        }

        await _payoutRepository.SaveChangesAsync();
        await _emails.PayoutRejected(payout);
        return Result.Ok();
    }

    /// <summary>An open payout always equals its commissions.</summary>
    private async Task RefreshPayoutAmount(long payoutId)
    {
        var payout = await _payoutRepository.Query().FirstOrDefaultAsync(x => x.Id == payoutId);
        if (payout == null || !OpenPayoutStatuses.Contains(payout.Status))
        {
            return;
        }

        payout.Amount = await _commissionRepository.Query().Where(x => x.PayoutId == payoutId).SumAsync(x => x.Amount);
        payout.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _payoutRepository.SaveChangesAsync();
    }

    private static string Truncate(string value, int length) =>
        string.IsNullOrEmpty(value) ? null : value.Length > length ? value[..length] : value;
}
