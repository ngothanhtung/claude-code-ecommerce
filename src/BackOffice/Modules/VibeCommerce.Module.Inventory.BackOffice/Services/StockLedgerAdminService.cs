using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.BackOffice.Security;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Inventory.BackOffice.ViewModels;
using VibeCommerce.Module.Inventory.Models;

namespace VibeCommerce.Module.Inventory.BackOffice.Services;

/// <summary>The stock ledger (every change, newest first), the stock card of a product in a warehouse, and the
/// stock report (opening – in – out – closing, with values, and the cost of goods sold).</summary>
public interface IStockLedgerAdminService
{
    Task<SmartTableResult<StockLedgerItem>> GetGrid(SmartTableParam param);

    Task<Result<StockCard>> GetStockCard(long warehouseId, long productId, string from, string to);

    Task<StockReport> GetReport(StockReportFilter filter);
}

public class StockLedgerAdminService(
    IRepository<StockMovement> movementRepository,
    IRepository<Stock> stockRepository,
    IRepository<Warehouse> warehouseRepository,
    IRepository<Product> productRepository,
    IBackOfficeContext backOffice) : IStockLedgerAdminService
{
    private readonly IRepository<StockMovement> _movementRepository = movementRepository;
    private readonly IRepository<Stock> _stockRepository = stockRepository;
    private readonly IRepository<Warehouse> _warehouseRepository = warehouseRepository;
    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IBackOfficeContext _backOffice = backOffice;

    public async Task<SmartTableResult<StockLedgerItem>> GetGrid(SmartTableParam param)
    {
        var query = _movementRepository.Query();
        var filter = param.ReadFilter<StockLedgerFilter>();
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            var byName = query.WhereContainsText(x => x.Product.Name, term).Select(x => x.Id);
            var bySku = query.WhereContainsText(x => x.Product.Sku, term).Select(x => x.Id);
            var bySource = query.WhereContainsText(x => x.SourceNumber, term).Select(x => x.Id);
            var byNote = query.WhereContainsText(x => x.Note, term).Select(x => x.Id);
            query = query.Where(x => byName.Contains(x.Id) || bySku.Contains(x.Id) || bySource.Contains(x.Id) || byNote.Contains(x.Id));
        }

        if (filter.Warehouse.Count > 0)
        {
            query = query.Where(x => filter.Warehouse.Contains(x.WarehouseId));
        }

        if (filter.ProductId is { } productId)
        {
            query = query.Where(x => x.ProductId == productId);
        }

        if (filter.OrderId is { } orderId)
        {
            query = query.Where(x => x.OrderId == orderId);
        }

        if (!string.IsNullOrWhiteSpace(filter.SourceType))
        {
            query = query.Where(x => x.SourceType == filter.SourceType);
            if (filter.SourceId is { } sourceId)
            {
                query = query.Where(x => x.SourceId == sourceId);
            }
        }

        if (filter.UserId is { } userId)
        {
            query = query.Where(x => x.CreatedById == userId);
        }

        var types = filter.Type.Select(x => (StockMovementType)x).ToHashSet();
        foreach (var group in filter.Group)
        {
            types.UnionWith(group switch
            {
                "in" => [.. StockMovementTypes.In, StockMovementType.Opening],
                "out" => StockMovementTypes.Out,
                "adjust" => StockMovementTypes.Adjustments,
                "auto" => StockMovementTypes.Automatic,
                "reserve" => [StockMovementType.Reserve, StockMovementType.Release],
                _ => []
            });
        }

        if (types.Count > 0)
        {
            var list = types.ToList();
            query = query.Where(x => list.Contains(x.Type));
        }

        query = query.WhereInDateRange(x => x.CreatedOn, filter.Created);
        var cost = await _backOffice.Can(Permissions.InventoryCost);
        var products = _productRepository.Query();
        return query.ToSmartTableResult(param, x => new StockLedgerItem(x.Id, x.CreatedOn, x.WarehouseId, x.Warehouse.Name, x.ProductId, x.Product.Name, x.Product.Sku,
            (int)x.Type, x.IsReversal, x.Quantity, x.ReservedChange, x.QuantityAfter, x.ReservedAfter,
            cost ? x.UnitCost : null, cost ? x.Value : null, cost ? x.AverageCostAfter : null,
            x.SourceType, x.SourceId, x.SourceNumber, x.OrderId,
            products.Where(p => p.Id == x.BundleProductId).Select(p => p.Name).FirstOrDefault(),
            x.CreatedBy.FullName, x.Note));
    }

    public async Task<Result<StockCard>> GetStockCard(long warehouseId, long productId, string from, string to)
    {
        var stock = await _stockRepository.Query().Include(x => x.Product).Include(x => x.Warehouse)
            .FirstOrDefaultAsync(x => x.WarehouseId == warehouseId && x.ProductId == productId);
        if (stock == null)
        {
            return Result.Fail<StockCard>(ResultErrors.NotFound);
        }

        var (start, end, fromDate, toDate) = Period(from, to);
        var cost = await _backOffice.Can(Permissions.InventoryCost);
        var rows = _movementRepository.Query().Where(x => x.WarehouseId == warehouseId && x.ProductId == productId);
        var opening = await rows.Where(x => x.CreatedOn < start).GroupBy(x => 1)
            .Select(g => new { Quantity = g.Sum(x => x.Quantity), Value = g.Sum(x => x.Value) }).FirstOrDefaultAsync();
        var period = await rows.Where(x => x.CreatedOn >= start && x.CreatedOn < end).OrderBy(x => x.Id)
            .Select(x => new StockLedgerItem(x.Id, x.CreatedOn, x.WarehouseId, x.Warehouse.Name, x.ProductId, x.Product.Name, x.Product.Sku,
                (int)x.Type, x.IsReversal, x.Quantity, x.ReservedChange, x.QuantityAfter, x.ReservedAfter,
                cost ? x.UnitCost : null, cost ? x.Value : null, cost ? x.AverageCostAfter : null,
                x.SourceType, x.SourceId, x.SourceNumber, x.OrderId, null, x.CreatedBy.FullName, x.Note))
            .ToListAsync();

        int Sum(IEnumerable<StockMovementType> types) => period.Where(x => types.Contains((StockMovementType)x.Type)).Sum(x => x.Quantity);
        decimal SumValue(IEnumerable<StockMovementType> types) => period.Where(x => types.Contains((StockMovementType)x.Type)).Sum(x => x.Value ?? 0);
        var inTypes = StockMovementTypes.In.Append(StockMovementType.Opening).ToList();
        var card = new StockCard
        {
            ProductId = productId,
            ProductName = stock.Product.Name,
            Sku = stock.Product.Sku,
            WarehouseId = warehouseId,
            WarehouseName = stock.Warehouse.Name,
            From = fromDate,
            To = toDate,
            OpeningQuantity = opening?.Quantity ?? 0,
            InQuantity = Sum(inTypes),
            OutQuantity = -Sum(StockMovementTypes.Out),
            AdjustQuantity = Sum(StockMovementTypes.Adjustments),
            Quantity = stock.Quantity,
            ReservedQuantity = stock.ReservedQuantity,
            Rows = period
        };
        card.ClosingQuantity = card.OpeningQuantity + card.InQuantity - card.OutQuantity + card.AdjustQuantity;
        if (cost)
        {
            card.OpeningValue = opening?.Value ?? 0;
            card.InValue = SumValue(inTypes);
            card.OutValue = -SumValue(StockMovementTypes.Out);
            card.AdjustValue = SumValue(StockMovementTypes.Adjustments);
            card.ClosingValue = card.OpeningValue + card.InValue - card.OutValue + card.AdjustValue;
            card.AverageCost = stock.AverageCost;
        }

        return Result.Ok(card);
    }

    public async Task<StockReport> GetReport(StockReportFilter filter)
    {
        var (start, end, fromDate, toDate) = Period(filter.From, filter.To);
        var cost = await _backOffice.Can(Permissions.InventoryCost);
        var movements = _movementRepository.Query();
        if (filter.WarehouseId is { } warehouseId)
        {
            movements = movements.Where(x => x.WarehouseId == warehouseId);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var byName = movements.WhereContainsText(x => x.Product.Name, filter.Search).Select(x => x.Id);
            var bySku = movements.WhereContainsText(x => x.Product.Sku, filter.Search).Select(x => x.Id);
            movements = movements.Where(x => byName.Contains(x.Id) || bySku.Contains(x.Id));
        }

        var inTypes = StockMovementTypes.In.Append(StockMovementType.Opening).ToList();
        var outTypes = StockMovementTypes.Out.ToList();
        var adjustTypes = StockMovementTypes.Adjustments.ToList();
        var opening = await movements.Where(x => x.CreatedOn < start).GroupBy(x => x.ProductId)
            .Select(g => new { ProductId = g.Key, Quantity = g.Sum(x => x.Quantity), Value = g.Sum(x => x.Value) })
            .ToDictionaryAsync(x => x.ProductId);
        var period = await movements.Where(x => x.CreatedOn >= start && x.CreatedOn < end).GroupBy(x => x.ProductId)
            .Select(g => new
            {
                ProductId = g.Key,
                InQuantity = g.Where(x => inTypes.Contains(x.Type)).Sum(x => x.Quantity),
                InValue = g.Where(x => inTypes.Contains(x.Type)).Sum(x => x.Value),
                OutQuantity = -g.Where(x => outTypes.Contains(x.Type)).Sum(x => x.Quantity),
                OutValue = -g.Where(x => outTypes.Contains(x.Type)).Sum(x => x.Value),
                AdjustQuantity = g.Where(x => adjustTypes.Contains(x.Type)).Sum(x => x.Quantity),
                AdjustValue = g.Where(x => adjustTypes.Contains(x.Type)).Sum(x => x.Value),
                Moved = g.Count(x => x.Quantity != 0)
            })
            .ToDictionaryAsync(x => x.ProductId);

        var productIds = opening.Keys.Union(period.Keys).ToList();
        var products = await _productRepository.Query().Where(x => productIds.Contains(x.Id)).Select(x => new { x.Id, x.Name, x.Sku }).ToDictionaryAsync(x => x.Id);
        decimal? Money(decimal value) => cost ? Math.Round(value, 2) : null;

        var rows = new List<StockReportRow>();
        foreach (var productId in productIds)
        {
            var o = opening.GetValueOrDefault(productId);
            var p = period.GetValueOrDefault(productId);
            var openingQuantity = o?.Quantity ?? 0;
            var openingValue = o?.Value ?? 0;
            var inQuantity = p?.InQuantity ?? 0;
            var outQuantity = p?.OutQuantity ?? 0;
            var adjustQuantity = p?.AdjustQuantity ?? 0;
            var closingQuantity = openingQuantity + inQuantity - outQuantity + adjustQuantity;
            if (filter.HideEmpty && openingQuantity == 0 && closingQuantity == 0 && (p?.Moved ?? 0) == 0)
            {
                continue;
            }

            var closingValue = openingValue + (p?.InValue ?? 0) - (p?.OutValue ?? 0) + (p?.AdjustValue ?? 0);
            var product = products.GetValueOrDefault(productId);
            rows.Add(new StockReportRow(productId, product?.Name, product?.Sku, openingQuantity, Money(openingValue), inQuantity, Money(p?.InValue ?? 0),
                outQuantity, Money(p?.OutValue ?? 0), adjustQuantity, Money(p?.AdjustValue ?? 0), closingQuantity, Money(closingValue)));
        }

        rows = [.. rows.OrderBy(x => x.ProductName, StringComparer.Create(CultureInfo.GetCultureInfo("vi-VN"), true))];
        var sales = await movements.Where(x => x.CreatedOn >= start && x.CreatedOn < end
                && (x.Type == StockMovementType.Sale || x.Type == StockMovementType.ShipmentReturn || x.Type == StockMovementType.CustomerReturn))
            .GroupBy(x => 1)
            .Select(g => new { Quantity = -g.Sum(x => x.Quantity), Value = -g.Sum(x => x.Value) })
            .FirstOrDefaultAsync();

        var stocks = _stockRepository.Query();
        if (filter.WarehouseId is { } only)
        {
            stocks = stocks.Where(x => x.WarehouseId == only);
        }

        var warehouses = await stocks.GroupBy(x => new { x.WarehouseId, x.Warehouse.Name })
            .Select(g => new { g.Key.WarehouseId, g.Key.Name, Quantity = g.Sum(x => x.Quantity), Reserved = g.Sum(x => x.ReservedQuantity), Value = g.Sum(x => x.Quantity * x.AverageCost) })
            .ToListAsync();

        return new StockReport
        {
            From = fromDate,
            To = toDate,
            Rows = rows,
            Totals = new StockReportRow(0, null, null, rows.Sum(x => x.OpeningQuantity), Total(rows, x => x.OpeningValue, cost), rows.Sum(x => x.InQuantity),
                Total(rows, x => x.InValue, cost), rows.Sum(x => x.OutQuantity), Total(rows, x => x.OutValue, cost), rows.Sum(x => x.AdjustQuantity),
                Total(rows, x => x.AdjustValue, cost), rows.Sum(x => x.ClosingQuantity), Total(rows, x => x.ClosingValue, cost)),
            SoldQuantity = sales?.Quantity ?? 0,
            CostOfGoodsSold = cost ? Math.Round(sales?.Value ?? 0, 2) : null,
            Warehouses = [.. warehouses.OrderBy(x => x.Name).Select(x => new WarehouseValue(x.WarehouseId, x.Name, x.Quantity, x.Reserved, cost ? Math.Round(x.Value, 2) : null))],
            CanSeeCost = cost
        };
    }

    private static decimal? Total(IEnumerable<StockReportRow> rows, Func<StockReportRow, decimal?> value, bool cost) =>
        cost ? rows.Sum(x => value(x) ?? 0) : null;

    /// <summary>Store-local days from..to (inclusive) as UTC instants [start, end); default this month up to today.</summary>
    private static (DateTimeOffset Start, DateTimeOffset End, DateOnly From, DateOnly To) Period(string from, string to)
    {
        var today = StoreTime.Today;
        var fromDate = DateOnly.TryParseExact(from, "yyyy-MM-dd", out var f) ? f : new DateOnly(today.Year, today.Month, 1);
        var toDate = DateOnly.TryParseExact(to, "yyyy-MM-dd", out var t) ? t : today;
        if (toDate < fromDate)
        {
            (fromDate, toDate) = (toDate, fromDate);
        }

        return (StoreTime.StartOfStoreDay(fromDate), StoreTime.StartOfStoreDay(toDate.AddDays(1)), fromDate, toDate);
    }
}
