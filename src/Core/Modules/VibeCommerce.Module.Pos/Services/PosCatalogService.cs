using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Inventory.Models;

namespace VibeCommerce.Module.Pos.Services;

/// <summary>
/// A product the register can sell. <see cref="Available"/> = units sellable from the register's warehouse now (on hand −
/// held; a combo's from its components), null when stock is not tracked. <see cref="CurrentPrice"/> is the price now
/// (sale price inside its window); the app re-evaluates the window from the special price fields while offline.
/// <see cref="CategoryIds"/>: the product's categories (a variant's are its parent's), for the restaurant menu.
/// </summary>
public record PosCatalogItem(
    long Id,
    string Name,
    string Sku,
    string Gtin,
    decimal Price,
    decimal? OldPrice,
    decimal? SpecialPrice,
    DateTimeOffset? SpecialPriceStart,
    DateTimeOffset? SpecialPriceEnd,
    decimal CurrentPrice,
    string ThumbnailUrl,
    int? Available,
    long? ParentId,
    string ParentName,
    IList<long> CategoryIds = null);

/// <summary>A code lookup: one item, or the sellable variants of the product whose code was scanned.</summary>
public record PosLookupResult(PosCatalogItem Item, IList<PosCatalogItem> Variants);

/// <summary>
/// One page of the register's catalog. <see cref="NextAfterId"/> = pass it as <c>afterId</c> for the next page (null =
/// last page). With <c>since</c>: products changed after it that are sellable, and ids of changed ones that no longer are.
/// </summary>
public record PosCatalogPage(DateTimeOffset ServerTime, IList<PosCatalogItem> Products, IList<long> RemovedIds, long? NextAfterId);

/// <summary>
/// Products for the cash register (spec <c>pos-sales</c>, "Tra sản phẩm theo mã" and "Dữ liệu danh mục"): published
/// products of the store itself (no vendor's), orderable, no gift cards, no parent with variants (a variant also needs its
/// parent to be sellable). Stock is the register's warehouse only.
/// </summary>
public interface IPosCatalogService
{
    /// <summary>Exact GTIN first, then SKU ignoring case. Nothing sellable = <see cref="PosErrors.ProductNotFound"/>.</summary>
    Task<Result<PosLookupResult>> Lookup(string code, long warehouseId);

    /// <summary>Full catalog (no <paramref name="since"/>) or what changed after it, paged by id.</summary>
    Task<PosCatalogPage> GetCatalog(long warehouseId, DateTimeOffset? since, long afterId = 0, int limit = PosCatalogService.PageSize);

    /// <summary>The given products as the register sees them (unsellable ones left out).</summary>
    Task<IList<PosCatalogItem>> GetItems(IEnumerable<long> productIds, long warehouseId);
}

public class PosCatalogService(
    IRepository<Product> productRepository,
    IRepository<ProductLink> linkRepository,
    IRepository<Stock> stockRepository,
    IRepository<ProductComponent> componentRepository,
    IRepository<StockMovement> movementRepository,
    IProductPricingService pricing,
    IMediaService mediaService) : IPosCatalogService
{
    public const int PageSize = 500;

    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IRepository<ProductLink> _linkRepository = linkRepository;
    private readonly IRepository<Stock> _stockRepository = stockRepository;
    private readonly IRepository<ProductComponent> _componentRepository = componentRepository;
    private readonly IRepository<StockMovement> _movementRepository = movementRepository;
    private readonly IProductPricingService _pricing = pricing;
    private readonly IMediaService _mediaService = mediaService;

    /// <summary>What a product itself needs to be sold at the counter (a parent with variants is never sold as a line).</summary>
    private static readonly Expression<Func<Product, bool>> Orderable = x =>
        x.IsPublished && !x.IsDeleted && x.IsAllowToOrder && !x.IsCallForPricing && x.VendorId == null && !x.IsGiftCard;

    private IQueryable<ProductLink> Variations() => _linkRepository.Query().Where(l => l.LinkType == ProductLinkType.Super);

    /// <summary>Sellable products: orderable, not a parent with variants, and a variant's parent orderable too.</summary>
    private IQueryable<Product> Sellable()
    {
        var variations = Variations();
        return _productRepository.Query()
            .Where(Orderable)
            .Where(x => !x.HasOptions && !variations.Any(l => l.ProductId == x.Id))
            .Where(x => !variations.Any(l => l.LinkedProductId == x.Id && !(
                l.Product.IsPublished && !l.Product.IsDeleted && l.Product.IsAllowToOrder && !l.Product.IsCallForPricing
                && l.Product.VendorId == null && !l.Product.IsGiftCard)));
    }

    public async Task<Result<PosLookupResult>> Lookup(string code, long warehouseId)
    {
        code = code?.Trim();
        if (string.IsNullOrEmpty(code))
        {
            return Result.Fail<PosLookupResult>(PosErrors.ProductNotFound);
        }

        var lower = code.ToLowerInvariant();
        var candidates = await _productRepository.Query()
            .Where(Orderable)
            .Where(x => x.Gtin == code || (x.Sku != null && x.Sku.ToLower() == lower))
            .Select(x => new { x.Id, ByGtin = x.Gtin == code })
            .ToListAsync();

        foreach (var id in candidates.OrderByDescending(x => x.ByGtin).ThenBy(x => x.Id).Select(x => x.Id))
        {
            var item = (await GetItems([id], warehouseId)).FirstOrDefault();
            if (item != null)
            {
                return Result.Ok(new PosLookupResult(item, []));
            }

            var variantIds = await Variations().Where(l => l.ProductId == id).Select(l => l.LinkedProductId).ToListAsync();
            if (variantIds.Count > 0)
            {
                var variants = await GetItems(variantIds, warehouseId);
                if (variants.Count > 0)
                {
                    return Result.Ok(new PosLookupResult(null, variants));
                }
            }
        }

        return Result.Fail<PosLookupResult>(PosErrors.ProductNotFound);
    }

    public async Task<PosCatalogPage> GetCatalog(long warehouseId, DateTimeOffset? since, long afterId = 0, int limit = PageSize)
    {
        // Taken before reading, so a change made while this runs is picked up by the next sync.
        var serverTime = DateTimeOffset.UtcNow;
        limit = Math.Clamp(limit, 1, PageSize);

        if (since == null)
        {
            var rows = await Project(Sellable().Where(x => x.Id > afterId).OrderBy(x => x.Id).Take(limit)).ToListAsync();
            return new PosCatalogPage(serverTime, await ToItems(rows, warehouseId), [], rows.Count == limit ? rows[^1].Id : null);
        }

        var from = since.Value;
        var updated = _productRepository.Query().Where(x => x.LatestUpdatedOn > from).Select(x => x.Id);
        var moved = _movementRepository.Query().Where(m => m.WarehouseId == warehouseId && m.CreatedOn > from).Select(m => m.ProductId);
        var variantsOfUpdated = Variations().Where(l => l.Product.LatestUpdatedOn > from).Select(l => l.LinkedProductId);
        var combosOfMoved = _componentRepository.Query().Where(c => moved.Contains(c.ComponentId)).Select(c => c.ProductId);
        var pageIds = await updated.Union(moved).Union(variantsOfUpdated).Union(combosOfMoved)
            .Where(id => id > afterId)
            .OrderBy(id => id)
            .Take(limit)
            .ToListAsync();

        var items = await GetItems(pageIds, warehouseId);
        var sellable = items.Select(x => x.Id).ToHashSet();
        return new PosCatalogPage(serverTime, items, [.. pageIds.Where(id => !sellable.Contains(id))],
            pageIds.Count == limit ? pageIds[^1] : null);
    }

    public async Task<IList<PosCatalogItem>> GetItems(IEnumerable<long> productIds, long warehouseId)
    {
        var ids = productIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var rows = await Project(Sellable().Where(x => ids.Contains(x.Id)).OrderBy(x => x.Id)).ToListAsync();
        return await ToItems(rows, warehouseId);
    }

    private sealed record Row(
        long Id,
        string Name,
        string Sku,
        string Gtin,
        decimal Price,
        decimal? OldPrice,
        decimal? SpecialPrice,
        DateTimeOffset? SpecialPriceStart,
        DateTimeOffset? SpecialPriceEnd,
        bool Tracked,
        string Thumbnail,
        List<long> CategoryIds);

    private static IQueryable<Row> Project(IQueryable<Product> query) =>
        query.Select(x => new Row(x.Id, x.Name, x.Sku, x.Gtin, x.Price, x.OldPrice, x.SpecialPrice, x.SpecialPriceStart, x.SpecialPriceEnd,
            x.StockTrackingIsEnabled, x.ThumbnailImage == null ? null : x.ThumbnailImage.FileName,
            x.Categories.Select(c => c.CategoryId).ToList()));

    private async Task<IList<PosCatalogItem>> ToItems(List<Row> rows, long warehouseId)
    {
        if (rows.Count == 0)
        {
            return [];
        }

        var ids = rows.Select(x => x.Id).ToList();
        var parents = (await Variations().Where(l => ids.Contains(l.LinkedProductId))
                .Select(l => new { l.LinkedProductId, l.ProductId, l.Product.Name, CategoryIds = l.Product.Categories.Select(c => c.CategoryId).ToList() })
                .ToListAsync())
            .GroupBy(x => x.LinkedProductId)
            .ToDictionary(g => g.Key, g => g.First());
        var available = await Available(rows, warehouseId);

        return [.. rows.Select(x =>
        {
            var parent = parents.GetValueOrDefault(x.Id);
            return new PosCatalogItem(
                x.Id, x.Name, x.Sku, x.Gtin, x.Price, x.OldPrice, x.SpecialPrice, x.SpecialPriceStart, x.SpecialPriceEnd,
                _pricing.CalculateProductPrice(x.Price, x.OldPrice, x.SpecialPrice, x.SpecialPriceStart, x.SpecialPriceEnd).Price,
                x.Thumbnail == null ? null : _mediaService.GetMediaUrl(x.Thumbnail),
                available[x.Id],
                parent?.ProductId,
                parent?.Name,
                [.. (x.CategoryIds ?? []).Concat(parent?.CategoryIds ?? []).Distinct().Order()]);
        })];
    }

    /// <summary>Units sellable from the warehouse: on hand − held; a combo's = its scarcest tracked component ÷ units.</summary>
    private async Task<Dictionary<long, int?>> Available(List<Row> rows, long warehouseId)
    {
        var tracked = rows.Where(x => x.Tracked).Select(x => x.Id).ToList();
        var components = tracked.Count == 0
            ? []
            : await _componentRepository.Query()
                .Where(c => tracked.Contains(c.ProductId) && c.Quantity > 0 && c.Component.StockTrackingIsEnabled)
                .Select(c => new { c.ProductId, c.ComponentId, c.Quantity })
                .ToListAsync();
        var combos = await _componentRepository.Query().Where(c => tracked.Contains(c.ProductId)).Select(c => c.ProductId).Distinct().ToListAsync();

        var stockIds = tracked.Concat(components.Select(c => c.ComponentId)).Distinct().ToList();
        var stock = stockIds.Count == 0
            ? []
            : await _stockRepository.Query()
                .Where(s => s.WarehouseId == warehouseId && stockIds.Contains(s.ProductId))
                .Select(s => new { s.ProductId, Available = s.Quantity - s.ReservedQuantity })
                .ToDictionaryAsync(s => s.ProductId, s => Math.Max(0, s.Available));

        var result = new Dictionary<long, int?>();
        foreach (var row in rows)
        {
            if (!row.Tracked)
            {
                result[row.Id] = null;
            }
            else if (combos.Contains(row.Id))
            {
                var parts = components.Where(c => c.ProductId == row.Id).ToList();
                // A combo of untracked components only is never short.
                result[row.Id] = parts.Count == 0 ? null : parts.Min(c => stock.GetValueOrDefault(c.ComponentId) / c.Quantity);
            }
            else
            {
                result[row.Id] = stock.GetValueOrDefault(row.Id);
            }
        }

        return result;
    }
}
