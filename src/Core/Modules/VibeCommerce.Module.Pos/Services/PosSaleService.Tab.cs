using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Module.Checkouts.ViewModels;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Pos.Models;

namespace VibeCommerce.Module.Pos.Services;

/// <summary>Items of a tab a bill pays: <paramref name="Quantity"/> units of the tab line <paramref name="LineId"/>.</summary>
public record PosTabAllocation(long LineId, int Quantity);

/// <summary>What makes a sale a bill of a tab: which tab, which items, its type (for the service charge) and the order note.</summary>
public record PosTabSale(long TabId, PosTabType Type, IList<PosTabAllocation> Allocations, string OrderNote);

public partial class PosSaleService
{
    public Task<PosSellResult> SellTab(PosSaleContext context, PosSellRequest request, PosTabSale tab) =>
        SellCore(context, request, tab ?? throw new ArgumentNullException(nameof(tab)));

    /// <summary>
    /// The tab's lines (tracked) when every allocation still fits what is left to pay of an open tab of the register; null
    /// otherwise (another bill paid them meanwhile, an item was voided, the tab closed).
    /// </summary>
    private async Task<List<PosTabLine>> LockedTabLines(long registerId, PosTabSale tab)
    {
        var open = await _tabRepository.Query().AnyAsync(x => x.Id == tab.TabId && x.RegisterId == registerId && x.Status == PosTabStatus.Open);
        if (!open || tab.Allocations.Count == 0)
        {
            return null;
        }

        var lines = await _tabLineRepository.Query().Where(x => x.TabId == tab.TabId).ToListAsync();
        foreach (var group in tab.Allocations.GroupBy(x => x.LineId))
        {
            var line = lines.FirstOrDefault(x => x.Id == group.Key);
            var quantity = group.Sum(x => x.Quantity);
            if (line == null || quantity <= 0 || quantity > Remaining(line))
            {
                return null;
            }
        }

        return lines;
    }

    public static int Remaining(PosTabLine line) => Math.Max(0, line.Quantity - line.VoidedQuantity - line.PaidQuantity);

    /// <summary>Adds (<paramref name="sign"/> = 1) or gives back (−1) the paid quantities of a bill.</summary>
    private static void ApplyAllocations(IList<PosTabLine> lines, IEnumerable<PosTabAllocation> allocations, int sign)
    {
        foreach (var allocation in allocations)
        {
            var line = lines.FirstOrDefault(x => x.Id == allocation.LineId);
            if (line != null)
            {
                line.PaidQuantity = Math.Clamp(line.PaidQuantity + (sign * allocation.Quantity), 0, line.Quantity - line.VoidedQuantity);
            }
        }
    }

    /// <summary>Service charge of a bill: the settings' percentage of what the goods cost after discounts.</summary>
    private decimal ServiceCharge(PosTabType type, CheckoutVm priced)
    {
        var decimals = Math.Clamp(_configuration.GetValue("Global.CurrencyDecimalPlace", 0), 0, 4);
        return PosSettings.Read(_configuration).ServiceCharge(type, priced.SubTotal - priced.Discount, decimals);
    }

    /// <summary>
    /// Closes the tab when everything ordered (and not voided) is paid and no transfer is awaited. Saves; returns whether
    /// it closed.
    /// </summary>
    private async Task<bool> CloseTabIfSettled(long tabId, long userId)
    {
        var tab = await _tabRepository.Query().Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == tabId);
        if (tab == null || tab.Status != PosTabStatus.Open)
        {
            return false;
        }

        var pending = await _saleRepository.Query()
            .AnyAsync(x => x.TabId == tabId && x.Order.OrderStatus == OrderStatus.PendingPayment);
        if (!IsSettled(tab.Lines, pending))
        {
            return false;
        }

        tab.Status = PosTabStatus.Closed;
        tab.ClosedOn = DateTimeOffset.UtcNow;
        tab.ClosedById = userId;
        tab.LatestUpdatedOn = tab.ClosedOn.Value;
        await _tabRepository.SaveChangesAsync();
        return true;
    }

    /// <summary>Something was ordered, all of it is paid or voided, and no bill waits for a transfer.</summary>
    public static bool IsSettled(IEnumerable<PosTabLine> lines, bool hasPendingBill)
    {
        var list = lines.ToList();
        return !hasPendingBill && list.Any(x => x.PaidQuantity > 0) && list.All(x => Remaining(x) == 0);
    }

    /// <summary>A cancelled transfer of a tab bill: its items are to pay again.</summary>
    private async Task ReleaseTabBill(PosSale sale)
    {
        if (sale.TabId == null || string.IsNullOrEmpty(sale.TabAllocations))
        {
            return;
        }

        await _store.LockTab(sale.TabId.Value);
        var allocations = VibeJson.Deserialize<List<PosTabAllocation>>(sale.TabAllocations) ?? [];
        var ids = allocations.Select(x => x.LineId).ToList();
        var lines = await _tabLineRepository.Query().Where(x => ids.Contains(x.Id)).ToListAsync();
        ApplyAllocations(lines, allocations, -1);
        var tab = await _tabRepository.Query().FirstOrDefaultAsync(x => x.Id == sale.TabId);
        if (tab != null)
        {
            tab.LatestUpdatedOn = DateTimeOffset.UtcNow;
        }

        await _tabLineRepository.SaveChangesAsync();
    }
}
