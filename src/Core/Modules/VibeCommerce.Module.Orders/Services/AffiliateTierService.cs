using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Orders.Services;

/// <summary>Where an affiliate stands: its tier, the next one and the approved sales counted.</summary>
public sealed record AffiliateTierProgress(AffiliateTier Current, AffiliateTier Next, decimal Sales, int PeriodDays, bool IsLocked)
{
    /// <summary>Sales still needed for <see cref="Next"/>; null when there is no next tier.</summary>
    public decimal? Remaining => Next == null ? null : Math.Max(0, Next.MinSales - Sales);
}

/// <summary>
/// Tiers follow the approved sales of the affiliate (approved and paid commissions, adjustments included; setting
/// Affiliates.TierPeriodDays: all time or the last N days): the highest tier whose minimum is reached, up or down, unless
/// the store locked the tier. Refreshed when commissions are approved, by the hourly job and when tiers change.
/// </summary>
public interface IAffiliateTierService
{
    /// <summary>Tiers by minimum sales.</summary>
    Task<IList<AffiliateTier>> GetTiers();

    Task<decimal> QualifiedSales(long affiliateId);

    Task<AffiliateTierProgress> GetProgress(long affiliateId);

    /// <summary>Places the affiliate in the tier its sales reach (emails it when it moves up). True when the tier changed.</summary>
    Task<bool> Refresh(long affiliateId);

    /// <summary><see cref="Refresh"/> for every affiliate whose tier is not locked.</summary>
    Task RefreshAll();
}

public class AffiliateTierService(
    IRepository<AffiliateTier> tierRepository,
    IRepository<Affiliate> affiliateRepository,
    IRepository<AffiliateCommission> commissionRepository,
    IAffiliateEmailService emails,
    IConfiguration configuration) : IAffiliateTierService
{
    private readonly IRepository<AffiliateTier> _tierRepository = tierRepository;
    private readonly IRepository<Affiliate> _affiliateRepository = affiliateRepository;
    private readonly IRepository<AffiliateCommission> _commissionRepository = commissionRepository;
    private readonly IAffiliateEmailService _emails = emails;
    private readonly IConfiguration _configuration = configuration;

    private int PeriodDays => AffiliateSettings.Read(_configuration).TierPeriodDays;

    public async Task<IList<AffiliateTier>> GetTiers() =>
        await _tierRepository.Query().AsNoTracking().OrderBy(x => x.MinSales).ThenBy(x => x.Id).ToListAsync();

    /// <summary>Approved and paid commissions (adjustments included) of orders inside the tier period.</summary>
    private IQueryable<AffiliateCommission> Qualifying()
    {
        var query = _commissionRepository.Query()
            .Where(x => x.Status == AffiliateCommissionStatus.Approved || x.Status == AffiliateCommissionStatus.Paid);
        var days = PeriodDays;
        if (days > 0)
        {
            var from = DateTimeOffset.UtcNow.AddDays(-days);
            query = query.Where(x => x.Order.CreatedOn >= from);
        }

        return query;
    }

    public async Task<decimal> QualifiedSales(long affiliateId) =>
        await Qualifying().Where(x => x.AffiliateId == affiliateId).SumAsync(x => (decimal?)x.BaseAmount) ?? 0;

    public async Task<AffiliateTierProgress> GetProgress(long affiliateId)
    {
        var affiliate = await _affiliateRepository.Query().AsNoTracking().FirstOrDefaultAsync(x => x.Id == affiliateId);
        if (affiliate == null)
        {
            return null;
        }

        var tiers = await GetTiers();
        var sales = await QualifiedSales(affiliateId);
        var current = tiers.FirstOrDefault(x => x.Id == affiliate.TierId);
        var next = tiers.FirstOrDefault(x => x.MinSales > (current?.MinSales ?? -1) && x.Id != current?.Id);
        return new AffiliateTierProgress(current, affiliate.IsTierLocked ? null : next, sales, PeriodDays, affiliate.IsTierLocked);
    }

    /// <summary>The highest tier reached by <paramref name="sales"/>, or null.</summary>
    public static AffiliateTier TierFor(IEnumerable<AffiliateTier> tiers, decimal sales) =>
        tiers.Where(x => x.MinSales <= sales).OrderByDescending(x => x.MinSales).ThenByDescending(x => x.Id).FirstOrDefault();

    public async Task<bool> Refresh(long affiliateId)
    {
        var affiliate = await _affiliateRepository.Query().FirstOrDefaultAsync(x => x.Id == affiliateId && !x.IsDeleted);
        if (affiliate == null || affiliate.IsTierLocked)
        {
            return false;
        }

        var tiers = await GetTiers();
        return await Place(affiliate, tiers, await QualifiedSales(affiliateId));
    }

    public async Task RefreshAll()
    {
        var tiers = await GetTiers();
        var affiliates = await _affiliateRepository.Query().Where(x => !x.IsDeleted && !x.IsTierLocked).ToListAsync();
        if (affiliates.Count == 0)
        {
            return;
        }

        var sales = await Qualifying().GroupBy(x => x.AffiliateId)
            .Select(g => new { AffiliateId = g.Key, Sales = g.Sum(x => x.BaseAmount) })
            .ToDictionaryAsync(x => x.AffiliateId, x => x.Sales);
        foreach (var affiliate in affiliates)
        {
            await Place(affiliate, tiers, sales.GetValueOrDefault(affiliate.Id));
        }
    }

    private async Task<bool> Place(Affiliate affiliate, IList<AffiliateTier> tiers, decimal sales)
    {
        var target = TierFor(tiers, sales);
        if (affiliate.TierId == target?.Id)
        {
            return false;
        }

        var previous = tiers.FirstOrDefault(x => x.Id == affiliate.TierId);
        affiliate.TierId = target?.Id;
        affiliate.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _affiliateRepository.SaveChangesAsync();
        if (target != null && target.MinSales > 0 && (previous == null || target.MinSales > previous.MinSales)
            && affiliate.Status == AffiliateStatus.Active)
        {
            await _emails.TierUpgraded(affiliate.Id, target);
        }

        return true;
    }
}
