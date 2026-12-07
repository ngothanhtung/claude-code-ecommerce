using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Security;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Inventory.BackOffice.ViewModels;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Inventory.Services;

namespace VibeCommerce.Module.Inventory.BackOffice.Services;

/// <summary>
/// Physical counts: starting a count snapshots the quantity on hand of the products; staff enter what they counted;
/// approving posts counted − snapshot as count adjustments (so sales during the count are kept).
/// </summary>
public interface IStockCountAdminService
{
    Task<SmartTableResult<StockCountListItem>> GetGrid(SmartTableParam param);

    Task<Result<StockCountDetail>> Get(long id);

    Task<Result<long>> Create(StockCountCreateForm form);

    Task<Result> Save(long id, StockCountSaveForm form);

    Task<Result> Approve(long id);

    Task<Result> Cancel(long id);
}

public class StockCountAdminService(
    IRepository<StockCount> countRepository,
    IRepository<Stock> stockRepository,
    IRepository<Warehouse> warehouseRepository,
    IRepository<ProductComponent> componentRepository,
    IInventoryService inventory,
    IBackOfficeContext backOffice,
    IConfiguration configuration) : IStockCountAdminService
{
    private readonly IRepository<StockCount> _countRepository = countRepository;
    private readonly IRepository<Stock> _stockRepository = stockRepository;
    private readonly IRepository<Warehouse> _warehouseRepository = warehouseRepository;
    private readonly IRepository<ProductComponent> _componentRepository = componentRepository;
    private readonly IInventoryService _inventory = inventory;
    private readonly IBackOfficeContext _backOffice = backOffice;
    private readonly IConfiguration _configuration = configuration;

    public async Task<SmartTableResult<StockCountListItem>> GetGrid(SmartTableParam param)
    {
        var query = _countRepository.Query();
        var filter = param.ReadFilter<StockCountGridFilter>();
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var byNumber = query.WhereContainsText(x => x.Number, filter.Search).Select(x => x.Id);
            var byNote = query.WhereContainsText(x => x.Note, filter.Search).Select(x => x.Id);
            query = query.Where(x => byNumber.Contains(x.Id) || byNote.Contains(x.Id));
        }

        if (filter.Status.Count > 0)
        {
            var statuses = filter.Status.Select(x => (StockCountStatus)x).ToList();
            query = query.Where(x => statuses.Contains(x.Status));
        }

        if (filter.Warehouse.Count > 0)
        {
            query = query.Where(x => filter.Warehouse.Contains(x.WarehouseId));
        }

        query = query.WhereInDateRange(x => x.CreatedOn, filter.Created);
        return query.ToSmartTableResult(param, x => new StockCountListItem(x.Id, x.Number, x.Warehouse.Name, (int)x.Status, x.Items.Count,
            x.Items.Count(i => i.CountedQuantity != null),
            // Shortages and surpluses apart: a net figure would let them cancel each other out.
            x.Items.Where(i => i.CountedQuantity < i.SystemQuantity).Sum(i => i.SystemQuantity - i.CountedQuantity.Value),
            x.Items.Where(i => i.CountedQuantity > i.SystemQuantity).Sum(i => i.CountedQuantity.Value - i.SystemQuantity),
            x.CreatedBy.FullName, x.CreatedOn, x.CompletedOn));
    }

    public async Task<Result<StockCountDetail>> Get(long id)
    {
        var count = await Load(id);
        if (count == null)
        {
            return Result.Fail<StockCountDetail>(ResultErrors.NotFound);
        }

        var cost = await _backOffice.Can(Permissions.InventoryCost);
        var productIds = count.Items.Select(x => x.ProductId).ToList();
        var stocks = await _stockRepository.Query().Where(x => x.WarehouseId == count.WarehouseId && productIds.Contains(x.ProductId)).ToListAsync();
        var user = await _backOffice.GetUser();
        var open = count.Status is StockCountStatus.Counting or StockCountStatus.Pending;
        var canApprove = await _backOffice.Can(Permissions.InventoryApprove);
        var blocked = ApproveBlocked(count, user.Id);

        return Result.Ok(new StockCountDetail
        {
            Id = count.Id,
            Number = count.Number,
            WarehouseId = count.WarehouseId,
            WarehouseName = count.Warehouse.Name,
            Status = (int)count.Status,
            Note = count.Note,
            CreatedBy = count.CreatedBy?.FullName,
            CreatedOn = count.CreatedOn,
            CompletedBy = count.CompletedBy?.FullName,
            CompletedOn = count.CompletedOn,
            CanEdit = open && await _backOffice.Can(Permissions.InventoryManage),
            CanApprove = open && canApprove && blocked == null && count.Items.Any(x => x.CountedQuantity != null),
            ApproveBlockedReason = open && canApprove ? blocked : null,
            CanSeeCost = cost,
            Items = [.. count.Items.OrderBy(x => x.Product.Name).Select(x =>
            {
                var stock = stocks.FirstOrDefault(s => s.ProductId == x.ProductId);
                var unitCost = open ? stock?.AverageCost ?? 0 : x.UnitCost;
                var difference = x.CountedQuantity - x.SystemQuantity;
                return new StockCountItemVm(x.Id, x.ProductId, x.Product.Name, x.Product.Sku, x.SystemQuantity, x.CountedQuantity, difference,
                    stock?.Quantity ?? 0, cost ? unitCost : null, cost && difference is { } d ? d * unitCost : null, x.Note);
            })]
        });
    }

    public async Task<Result<long>> Create(StockCountCreateForm form)
    {
        var warehouse = await _warehouseRepository.Query().FirstOrDefaultAsync(x => x.Id == form.WarehouseId);
        if (warehouse == null || !await _backOffice.CanManage(warehouse.VendorId))
        {
            return Result.Fail<long>("Chọn kho.");
        }

        if (await _countRepository.Query().AnyAsync(x => x.WarehouseId == form.WarehouseId && (x.Status == StockCountStatus.Counting || x.Status == StockCountStatus.Pending)))
        {
            return Result.Fail<long>($"Kho {warehouse.Name} đang có một đợt kiểm kê chưa xong.");
        }

        var kits = _componentRepository.Query().Select(c => c.ProductId);
        var stocks = _stockRepository.Query().Where(x => x.WarehouseId == form.WarehouseId && !x.Product.IsDeleted && !x.Product.HasOptions && !kits.Contains(x.ProductId));
        if (form.ProductIds?.Count > 0)
        {
            stocks = stocks.Where(x => form.ProductIds.Contains(x.ProductId));
        }

        var snapshot = await stocks.Select(x => new { x.ProductId, x.Quantity }).ToListAsync();
        if (snapshot.Count == 0)
        {
            return Result.Fail<long>("Kho chưa có sản phẩm để kiểm kê.");
        }

        var count = new StockCount
        {
            WarehouseId = form.WarehouseId,
            Note = string.IsNullOrWhiteSpace(form.Note) ? null : form.Note.Trim(),
            Status = StockCountStatus.Counting,
            CreatedById = (await _backOffice.GetUser()).Id,
            CreatedOn = DateTimeOffset.UtcNow,
            LatestUpdatedOn = DateTimeOffset.UtcNow,
            Items = [.. snapshot.Select(x => new StockCountItem { ProductId = x.ProductId, SystemQuantity = x.Quantity })]
        };

        using var transaction = _countRepository.BeginTransaction();
        _countRepository.Add(count);
        await _countRepository.SaveChangesAsync();
        count.Number = $"KK{count.Id:D6}";
        await _countRepository.SaveChangesAsync();
        await transaction.CommitAsync();
        return Result.Ok(count.Id);
    }

    public async Task<Result> Save(long id, StockCountSaveForm form)
    {
        var count = await Load(id);
        if (count == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (count.Status is not (StockCountStatus.Counting or StockCountStatus.Pending))
        {
            return Result.Fail("Đợt kiểm kê đã kết thúc.");
        }

        if (form.Items.Any(x => x.CountedQuantity < 0))
        {
            return Result.Fail("Số đếm được không được âm.");
        }

        foreach (var line in form.Items)
        {
            var item = count.Items.FirstOrDefault(x => x.Id == line.Id);
            if (item != null)
            {
                item.CountedQuantity = line.CountedQuantity;
                item.Note = string.IsNullOrWhiteSpace(line.Note) ? null : line.Note.Trim();
            }
        }

        count.Note = string.IsNullOrWhiteSpace(form.Note) ? null : form.Note.Trim();
        if (form.Submit)
        {
            if (!count.Items.Any(x => x.CountedQuantity != null))
            {
                return Result.Fail("Chưa nhập số đếm được của sản phẩm nào.");
            }

            count.Status = StockCountStatus.Pending;
        }

        count.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _countRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> Approve(long id)
    {
        var count = await Load(id);
        if (count == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (count.Status is not (StockCountStatus.Counting or StockCountStatus.Pending))
        {
            return Result.Fail("Đợt kiểm kê đã kết thúc.");
        }

        var user = await _backOffice.GetUser();
        if (ApproveBlocked(count, user.Id) is { } blocked)
        {
            return Result.Fail(blocked);
        }

        var counted = count.Items.Where(x => x.CountedQuantity != null).ToList();
        if (counted.Count == 0)
        {
            return Result.Fail("Chưa nhập số đếm được của sản phẩm nào.");
        }

        await using var batch = await _inventory.Begin(counted.Select(x => x.ProductId));
        foreach (var item in counted)
        {
            item.UnitCost = batch.AverageCost(count.WarehouseId, item.ProductId);
            var difference = item.CountedQuantity.Value - item.SystemQuantity;
            if (difference == 0)
            {
                continue;
            }

            // On hand changed since the snapshot (sales…): apply the difference, never below zero.
            var onHand = batch.Stock(count.WarehouseId, item.ProductId)?.Quantity ?? 0;
            var change = Math.Max(difference, -onHand);
            var moved = batch.Move(new StockMove
            {
                WarehouseId = count.WarehouseId,
                ProductId = item.ProductId,
                Type = StockMovementType.CountAdjustment,
                Quantity = change,
                AllowBelowReserved = true,
                SourceType = StockSources.Count,
                SourceId = count.Id,
                SourceNumber = count.Number,
                UserId = user.Id,
                Note = $"Đếm được {item.CountedQuantity}, sổ sách lúc bắt đầu {item.SystemQuantity}" + (item.Note != null ? $": {item.Note}" : "")
            });
            if (!moved.Success)
            {
                return moved;
            }
        }

        count.Status = StockCountStatus.Completed;
        count.CompletedById = user.Id;
        count.CompletedOn = DateTimeOffset.UtcNow;
        count.LatestUpdatedOn = DateTimeOffset.UtcNow;
        return await batch.Commit();
    }

    public async Task<Result> Cancel(long id)
    {
        var count = await Load(id);
        if (count == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (count.Status is not (StockCountStatus.Counting or StockCountStatus.Pending))
        {
            return Result.Fail("Đợt kiểm kê đã kết thúc.");
        }

        count.Status = StockCountStatus.Cancelled;
        count.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _countRepository.SaveChangesAsync();
        return Result.Ok();
    }

    private string ApproveBlocked(StockCount count, long userId) =>
        InventorySettings.Read(_configuration).RequireSeparateApprover && count.CreatedById == userId
            ? "Cửa hàng yêu cầu người duyệt khác người lập phiếu."
            : null;

    private Task<StockCount> Load(long id) => _countRepository.Query()
        .Include(x => x.Items).ThenInclude(x => x.Product)
        .Include(x => x.Warehouse).Include(x => x.CreatedBy).Include(x => x.CompletedBy)
        .AsSplitQuery()
        .FirstOrDefaultAsync(x => x.Id == id);
}
