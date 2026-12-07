using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Templates;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.BackOffice.Security;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Inventory.BackOffice.ViewModels;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Inventory.Services;
using VibeCommerce.Module.Inventory.Templates;

namespace VibeCommerce.Module.Inventory.BackOffice.Services;

/// <summary>
/// Goods receipts, goods issues and transfers. Draft → (sent for approval) → approved = posted to the stock ledger
/// (transfers: out of the source when approved, into the destination when received). Posted documents are never edited:
/// canceling one writes reversal rows.
/// </summary>
public interface IStockDocumentAdminService
{
    Task<SmartTableResult<StockDocumentListItem>> GetGrid(StockDocumentType type, SmartTableParam param);

    Task<Result<StockDocumentDetail>> Get(long id);

    Task<Result<long>> Create(StockDocumentForm form);

    Task<Result> Update(long id, StockDocumentForm form);

    Task<Result> Delete(long id);

    Task<Result> Submit(long id);

    Task<Result> Approve(long id);

    Task<Result> Receive(long id);

    Task<Result> Cancel(long id, CancelForm form);

    Task<Result<byte[]>> Print(long id, CancellationToken cancellationToken);
}

public class StockDocumentAdminService(
    IRepository<StockDocument> documentRepository,
    IRepository<Warehouse> warehouseRepository,
    IRepository<Supplier> supplierRepository,
    IRepository<Product> productRepository,
    IRepository<ProductComponent> componentRepository,
    IRepository<Stock> stockRepository,
    IInventoryService inventory,
    IBackOfficeContext backOffice,
    IConfiguration configuration,
    ITemplateRenderer templateRenderer,
    IPdfConverter pdfConverter) : IStockDocumentAdminService
{
    private static readonly IDictionary<StockDocumentType, StockDocumentReason[]> Reasons = new Dictionary<StockDocumentType, StockDocumentReason[]>
    {
        [StockDocumentType.Receipt] = [StockDocumentReason.Purchase, StockDocumentReason.OtherReceipt],
        [StockDocumentType.Issue] = [StockDocumentReason.Damaged, StockDocumentReason.Expired, StockDocumentReason.InternalUse, StockDocumentReason.ReturnToSupplier,
            StockDocumentReason.Gift, StockDocumentReason.OtherIssue],
        [StockDocumentType.Transfer] = [StockDocumentReason.Transfer]
    };

    private readonly IRepository<StockDocument> _documentRepository = documentRepository;
    private readonly IRepository<Warehouse> _warehouseRepository = warehouseRepository;
    private readonly IRepository<Supplier> _supplierRepository = supplierRepository;
    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IRepository<ProductComponent> _componentRepository = componentRepository;
    private readonly IRepository<Stock> _stockRepository = stockRepository;
    private readonly IInventoryService _inventory = inventory;
    private readonly IBackOfficeContext _backOffice = backOffice;
    private readonly IConfiguration _configuration = configuration;
    private readonly ITemplateRenderer _templateRenderer = templateRenderer;
    private readonly IPdfConverter _pdfConverter = pdfConverter;

    public static string Prefix(StockDocumentType type) => type switch
    {
        StockDocumentType.Receipt => "PN",
        StockDocumentType.Issue => "PX",
        _ => "CK"
    };

    public async Task<SmartTableResult<StockDocumentListItem>> GetGrid(StockDocumentType type, SmartTableParam param)
    {
        var query = _documentRepository.Query().Where(x => x.Type == type);
        var filter = param.ReadFilter<StockDocumentGridFilter>();
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            var byNumber = query.WhereContainsText(x => x.Number, term).Select(x => x.Id);
            var byReference = query.WhereContainsText(x => x.Reference, term).Select(x => x.Id);
            var bySupplier = query.WhereContainsText(x => x.Supplier.Name, term).Select(x => x.Id);
            var byNote = query.WhereContainsText(x => x.Note, term).Select(x => x.Id);
            var byProduct = query.SelectMany(x => x.Items).WhereContainsText(x => x.Product.Name, term).Select(x => x.StockDocumentId);
            var bySku = query.SelectMany(x => x.Items).WhereContainsText(x => x.Product.Sku, term).Select(x => x.StockDocumentId);
            query = query.Where(x => byNumber.Contains(x.Id) || byReference.Contains(x.Id) || bySupplier.Contains(x.Id) || byNote.Contains(x.Id)
                || byProduct.Contains(x.Id) || bySku.Contains(x.Id));
        }

        if (filter.Status.Count > 0)
        {
            var statuses = filter.Status.Select(x => (StockDocumentStatus)x).ToList();
            query = query.Where(x => statuses.Contains(x.Status));
        }

        if (filter.Reason.Count > 0)
        {
            var reasons = filter.Reason.Select(x => (StockDocumentReason)x).ToList();
            query = query.Where(x => reasons.Contains(x.Reason));
        }

        if (filter.Warehouse.Count > 0)
        {
            query = query.Where(x => filter.Warehouse.Contains(x.WarehouseId) || (x.ToWarehouseId != null && filter.Warehouse.Contains(x.ToWarehouseId.Value)));
        }

        if (filter.Supplier.Count > 0)
        {
            query = query.Where(x => x.SupplierId != null && filter.Supplier.Contains(x.SupplierId.Value));
        }

        query = query.WhereInDateRange(x => x.DocumentDate, filter.Date);
        var cost = await _backOffice.Can(Permissions.InventoryCost);
        return query.ToSmartTableResult(param, x => new StockDocumentListItem(x.Id, x.Number, (int)x.Type, (int)x.Reason, (int)x.Status, x.DocumentDate,
            x.Warehouse.Name, x.ToWarehouse.Name, x.Supplier.Name, x.Reference, x.Items.Count, x.Items.Sum(i => i.Quantity),
            cost ? x.Items.Sum(i => i.Quantity * i.UnitCost) : null, x.CreatedBy.FullName, x.CreatedOn));
    }

    public async Task<Result<StockDocumentDetail>> Get(long id)
    {
        var document = await Load(id);
        if (document == null)
        {
            return Result.Fail<StockDocumentDetail>(ResultErrors.NotFound);
        }

        var cost = await _backOffice.Can(Permissions.InventoryCost);
        var productIds = document.Items.Select(x => x.ProductId).ToList();
        var stocks = await _stockRepository.Query().Where(x => x.WarehouseId == document.WarehouseId && productIds.Contains(x.ProductId)).ToListAsync();
        var user = await _backOffice.GetUser();
        var canManage = await _backOffice.Can(Permissions.InventoryManage);
        var canApprove = await _backOffice.Can(Permissions.InventoryApprove);
        var blocked = ApproveBlocked(document, user.Id);
        var open = document.Status is StockDocumentStatus.Draft or StockDocumentStatus.Pending;
        var posted = document.Status is StockDocumentStatus.Completed or StockDocumentStatus.InTransit;

        var items = document.Items.Select(x =>
        {
            var stock = stocks.FirstOrDefault(s => s.ProductId == x.ProductId);
            // Issues and transfers not posted yet are valued at today's average cost.
            var unitCost = document.Type == StockDocumentType.Receipt || !open ? x.UnitCost : stock?.AverageCost ?? 0;
            return new StockDocumentItemVm(x.Id, x.ProductId, x.Product.Name, x.Product.Sku, x.Quantity,
                cost || document.Type == StockDocumentType.Receipt && open ? unitCost : null,
                cost ? x.Quantity * unitCost : null,
                stock?.AvailableQuantity ?? 0, cost ? stock?.AverageCost : null, x.Note);
        }).ToList();

        return Result.Ok(new StockDocumentDetail
        {
            Id = document.Id,
            Number = document.Number,
            Type = (int)document.Type,
            Reason = (int)document.Reason,
            Status = (int)document.Status,
            WarehouseId = document.WarehouseId,
            WarehouseName = document.Warehouse.Name,
            ToWarehouseId = document.ToWarehouseId,
            ToWarehouseName = document.ToWarehouse?.Name,
            SupplierId = document.SupplierId,
            SupplierName = document.Supplier?.Name,
            DocumentDate = document.DocumentDate,
            Reference = document.Reference,
            Note = document.Note,
            CreatedBy = document.CreatedBy?.FullName,
            CreatedOn = document.CreatedOn,
            ApprovedBy = document.ApprovedBy?.FullName,
            ApprovedOn = document.ApprovedOn,
            ReceivedBy = document.ReceivedBy?.FullName,
            ReceivedOn = document.ReceivedOn,
            CancelledBy = document.CancelledBy?.FullName,
            CancelledOn = document.CancelledOn,
            CancelReason = document.CancelReason,
            Items = items,
            TotalQuantity = items.Sum(x => x.Quantity),
            TotalValue = cost ? items.Sum(x => x.Amount ?? 0) : null,
            CanEdit = document.Status == StockDocumentStatus.Draft && canManage,
            CanSubmit = document.Status == StockDocumentStatus.Draft && canManage,
            CanApprove = open && canApprove && blocked == null,
            ApproveBlockedReason = open && canApprove ? blocked : null,
            CanReceive = document.Status == StockDocumentStatus.InTransit && canManage,
            CanCancel = open ? canManage : posted && canApprove,
            CanSeeCost = cost
        });
    }

    public async Task<Result<long>> Create(StockDocumentForm form)
    {
        if (!Enum.IsDefined(typeof(StockDocumentType), form.Type))
        {
            return Result.Fail<long>("Loại phiếu không hợp lệ.");
        }

        var document = new StockDocument
        {
            Type = (StockDocumentType)form.Type,
            Status = StockDocumentStatus.Draft,
            CreatedById = (await _backOffice.GetUser()).Id,
            CreatedOn = DateTimeOffset.UtcNow
        };
        var applied = await Apply(document, form);
        if (!applied.Success)
        {
            return Result.Fail<long>(applied.Error);
        }

        using var transaction = _documentRepository.BeginTransaction();
        _documentRepository.Add(document);
        await _documentRepository.SaveChangesAsync();
        document.Number = $"{Prefix(document.Type)}{document.Id:D6}";
        await _documentRepository.SaveChangesAsync();
        await transaction.CommitAsync();
        return Result.Ok(document.Id);
    }

    public async Task<Result> Update(long id, StockDocumentForm form)
    {
        var document = await Load(id);
        if (document == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (document.Status != StockDocumentStatus.Draft)
        {
            return Result.Fail("Chỉ sửa được phiếu nháp.");
        }

        var applied = await Apply(document, form);
        if (!applied.Success)
        {
            return applied;
        }

        await _documentRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> Delete(long id)
    {
        var document = await Load(id);
        if (document == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (document.Status != StockDocumentStatus.Draft)
        {
            return Result.Fail("Chỉ xoá được phiếu nháp; phiếu đã gửi duyệt hoặc đã ghi sổ thì huỷ.");
        }

        _documentRepository.Remove(document);
        await _documentRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> Submit(long id)
    {
        var document = await Load(id);
        if (document == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (document.Status != StockDocumentStatus.Draft)
        {
            return Result.Fail("Phiếu không còn là nháp.");
        }

        var valid = await Validate(document);
        if (!valid.Success)
        {
            return valid;
        }

        document.Status = StockDocumentStatus.Pending;
        document.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _documentRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> Approve(long id)
    {
        var document = await Load(id);
        if (document == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (document.Status is not (StockDocumentStatus.Draft or StockDocumentStatus.Pending))
        {
            return Result.Fail("Phiếu đã được duyệt hoặc đã huỷ.");
        }

        var user = await _backOffice.GetUser();
        if (ApproveBlocked(document, user.Id) is { } blocked)
        {
            return Result.Fail(blocked);
        }

        var valid = await Validate(document);
        if (!valid.Success)
        {
            return valid;
        }

        await using var batch = await _inventory.Begin(document.Items.Select(x => x.ProductId));
        foreach (var item in document.Items)
        {
            var move = document.Type switch
            {
                StockDocumentType.Receipt => Move(document, item, document.WarehouseId, StockMovementType.Receipt, item.Quantity, item.UnitCost, false, user.Id),
                StockDocumentType.Issue => Move(document, item, document.WarehouseId, StockMovementType.Issue, -item.Quantity, null, false, user.Id),
                _ => Move(document, item, document.WarehouseId, StockMovementType.TransferOut, -item.Quantity, null, false, user.Id)
            };
            if (document.Type != StockDocumentType.Receipt)
            {
                // Goods leave at the average cost of the moment; the document keeps it (transfers carry it to the destination).
                item.UnitCost = batch.AverageCost(document.WarehouseId, item.ProductId);
            }

            var moved = batch.Move(move);
            if (!moved.Success)
            {
                return moved;
            }
        }

        document.Status = document.Type == StockDocumentType.Transfer ? StockDocumentStatus.InTransit : StockDocumentStatus.Completed;
        document.ApprovedById = user.Id;
        document.ApprovedOn = DateTimeOffset.UtcNow;
        document.LatestUpdatedOn = DateTimeOffset.UtcNow;
        return await batch.Commit();
    }

    public async Task<Result> Receive(long id)
    {
        var document = await Load(id);
        if (document == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (document.Status != StockDocumentStatus.InTransit || document.ToWarehouseId is not { } destination)
        {
            return Result.Fail("Chỉ nhận được phiếu chuyển kho đang chuyển.");
        }

        var user = await _backOffice.GetUser();
        await using var batch = await _inventory.Begin(document.Items.Select(x => x.ProductId));
        foreach (var item in document.Items)
        {
            var moved = batch.Move(Move(document, item, destination, StockMovementType.TransferIn, item.Quantity, item.UnitCost, false, user.Id));
            if (!moved.Success)
            {
                return moved;
            }
        }

        document.Status = StockDocumentStatus.Completed;
        document.ReceivedById = user.Id;
        document.ReceivedOn = DateTimeOffset.UtcNow;
        document.LatestUpdatedOn = DateTimeOffset.UtcNow;
        return await batch.Commit();
    }

    public async Task<Result> Cancel(long id, CancelForm form)
    {
        var document = await Load(id);
        if (document == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (document.Status == StockDocumentStatus.Cancelled)
        {
            return Result.Fail("Phiếu đã huỷ.");
        }

        var posted = document.Status is StockDocumentStatus.Completed or StockDocumentStatus.InTransit;
        if (posted && !await _backOffice.Can(Permissions.InventoryApprove))
        {
            return Result.Fail(ResultErrors.Forbidden);
        }

        if (posted && string.IsNullOrWhiteSpace(form?.Reason))
        {
            return Result.Fail("Nhập lý do huỷ phiếu đã ghi sổ.");
        }

        var user = await _backOffice.GetUser();
        document.Status = StockDocumentStatus.Cancelled;
        document.CancelledById = user.Id;
        document.CancelledOn = DateTimeOffset.UtcNow;
        document.CancelReason = form?.Reason?.Trim();
        document.LatestUpdatedOn = DateTimeOffset.UtcNow;
        if (!posted)
        {
            await _documentRepository.SaveChangesAsync();
            return Result.Ok();
        }

        // Reversal rows: the opposite of what the document posted, at the same costs.
        var received = document.ReceivedOn != null;
        await using var batch = await _inventory.Begin(document.Items.Select(x => x.ProductId));
        foreach (var item in document.Items)
        {
            var moves = document.Type switch
            {
                StockDocumentType.Receipt => [Move(document, item, document.WarehouseId, StockMovementType.Receipt, -item.Quantity, item.UnitCost, true, user.Id)],
                StockDocumentType.Issue => [Move(document, item, document.WarehouseId, StockMovementType.Issue, item.Quantity, item.UnitCost, true, user.Id)],
                _ => received
                    ? new[]
                    {
                        Move(document, item, document.ToWarehouseId!.Value, StockMovementType.TransferIn, -item.Quantity, item.UnitCost, true, user.Id),
                        Move(document, item, document.WarehouseId, StockMovementType.TransferOut, item.Quantity, item.UnitCost, true, user.Id)
                    }
                    : [Move(document, item, document.WarehouseId, StockMovementType.TransferOut, item.Quantity, item.UnitCost, true, user.Id)]
            };
            foreach (var move in moves)
            {
                var moved = batch.Move(move);
                if (!moved.Success)
                {
                    return Result.Fail("Không huỷ được phiếu: " + moved.Error);
                }
            }
        }

        return await batch.Commit();
    }

    public async Task<Result<byte[]>> Print(long id, CancellationToken cancellationToken)
    {
        var detail = await Get(id);
        if (!detail.Success)
        {
            return Result.Fail<byte[]>(detail.Error);
        }

        var d = detail.Value;
        var model = new StockDocumentPrint
        {
            Title = (StockDocumentType)d.Type switch
            {
                StockDocumentType.Receipt => "PHIẾU NHẬP KHO",
                StockDocumentType.Issue => "PHIẾU XUẤT KHO",
                _ => "PHIẾU CHUYỂN KHO"
            },
            Number = d.Number,
            Status = StatusLabel((StockDocumentStatus)d.Status),
            Reason = ReasonLabel((StockDocumentReason)d.Reason),
            DocumentDate = d.DocumentDate,
            WarehouseName = d.WarehouseName,
            ToWarehouseName = d.ToWarehouseName,
            SupplierName = d.SupplierName,
            Reference = d.Reference,
            Note = d.Note,
            CreatedBy = d.CreatedBy,
            ApprovedBy = d.ApprovedBy,
            ShowCost = d.CanSeeCost,
            TotalValue = d.TotalValue,
            Items = [.. d.Items.Select(x => new StockDocumentPrintItem(x.ProductName, x.Sku, x.Quantity, x.UnitCost, x.Amount, x.Note))]
        };
        var html = await _templateRenderer.RenderAsync<StockDocumentPdf>(new Dictionary<string, object> { [nameof(StockDocumentPdf.Model)] = model });
        return Result.Ok(await _pdfConverter.ConvertAsync(html, cancellationToken));
    }

    public static string StatusLabel(StockDocumentStatus status) => status switch
    {
        StockDocumentStatus.Draft => "Nháp",
        StockDocumentStatus.Pending => "Chờ duyệt",
        StockDocumentStatus.InTransit => "Đang chuyển",
        StockDocumentStatus.Completed => "Đã ghi sổ",
        _ => "Đã huỷ"
    };

    public static string ReasonLabel(StockDocumentReason reason) => reason switch
    {
        StockDocumentReason.Purchase => "Mua hàng",
        StockDocumentReason.OtherReceipt => "Nhập khác",
        StockDocumentReason.Damaged => "Hàng hỏng",
        StockDocumentReason.Expired => "Hết hạn",
        StockDocumentReason.InternalUse => "Dùng nội bộ",
        StockDocumentReason.ReturnToSupplier => "Trả nhà cung cấp",
        StockDocumentReason.Gift => "Tặng / khuyến mãi",
        StockDocumentReason.OtherIssue => "Xuất khác",
        _ => "Chuyển kho"
    };

    private string ApproveBlocked(StockDocument document, long userId) =>
        InventorySettings.Read(_configuration).RequireSeparateApprover && document.CreatedById == userId
            ? "Cửa hàng yêu cầu người duyệt khác người lập phiếu."
            : null;

    private static StockMove Move(StockDocument document, StockDocumentItem item, long warehouseId, StockMovementType type, int quantity, decimal? unitCost, bool reversal, long userId) => new()
    {
        WarehouseId = warehouseId,
        ProductId = item.ProductId,
        Type = type,
        Quantity = quantity,
        UnitCost = unitCost,
        IsReversal = reversal,
        SourceType = StockSources.Document,
        SourceId = document.Id,
        SourceNumber = document.Number,
        UserId = userId,
        Note = reversal ? $"Huỷ phiếu: {document.CancelReason}" : item.Note ?? document.Note
    };

    /// <summary>Copies the form onto a draft document, checking it.</summary>
    private async Task<Result> Apply(StockDocument document, StockDocumentForm form)
    {
        if (!Enum.IsDefined(typeof(StockDocumentReason), form.Reason) || !Reasons[document.Type].Contains((StockDocumentReason)form.Reason))
        {
            return Result.Fail("Chọn lý do của phiếu.");
        }

        var warehouses = await _warehouseRepository.Query().ToDictionaryAsync(x => x.Id);
        if (!warehouses.TryGetValue(form.WarehouseId, out var warehouse) || !await _backOffice.CanManage(warehouse.VendorId))
        {
            return Result.Fail("Chọn kho.");
        }

        if (document.Type == StockDocumentType.Transfer)
        {
            if (form.ToWarehouseId is not { } to || !warehouses.TryGetValue(to, out var destination) || !await _backOffice.CanManage(destination.VendorId))
            {
                return Result.Fail("Chọn kho nhận.");
            }

            if (to == form.WarehouseId)
            {
                return Result.Fail("Kho nhận phải khác kho xuất.");
            }
        }

        var reason = (StockDocumentReason)form.Reason;
        if (form.SupplierId is { } supplierId)
        {
            if (!await _supplierRepository.Query().AnyAsync(x => x.Id == supplierId))
            {
                return Result.Fail("Nhà cung cấp không tồn tại.");
            }
        }
        else if (reason is StockDocumentReason.Purchase or StockDocumentReason.ReturnToSupplier)
        {
            return Result.Fail("Chọn nhà cung cấp.");
        }

        var lines = form.Items ?? [];
        if (lines.Count == 0)
        {
            return Result.Fail("Thêm ít nhất một sản phẩm.");
        }

        if (lines.GroupBy(x => x.ProductId).Any(g => g.Count() > 1))
        {
            return Result.Fail("Mỗi sản phẩm chỉ có một dòng trên phiếu.");
        }

        if (lines.Any(x => x.Quantity <= 0))
        {
            return Result.Fail("Số lượng phải lớn hơn 0.");
        }

        if (lines.Any(x => x.UnitCost < 0))
        {
            return Result.Fail("Đơn giá không được âm.");
        }

        var productIds = lines.Select(x => x.ProductId).ToList();
        var products = await _productRepository.Query().Where(x => productIds.Contains(x.Id) && !x.IsDeleted && !x.HasOptions).Select(x => x.Id).ToListAsync();
        if (products.Count != productIds.Count)
        {
            return Result.Fail("Có sản phẩm không hợp lệ (đã xoá, hoặc là sản phẩm có biến thể: hãy chọn biến thể).");
        }

        if (await _componentRepository.Query().AnyAsync(x => productIds.Contains(x.ProductId)))
        {
            return Result.Fail("Combo không có tồn riêng: hãy nhập / xuất các thành phần của nó.");
        }

        document.Reason = reason;
        document.WarehouseId = form.WarehouseId;
        document.ToWarehouseId = document.Type == StockDocumentType.Transfer ? form.ToWarehouseId : null;
        document.SupplierId = document.Type == StockDocumentType.Transfer ? null : form.SupplierId;
        document.DocumentDate = form.DocumentDate ?? DateTimeOffset.UtcNow;
        document.Reference = Clean(form.Reference);
        document.Note = Clean(form.Note);
        document.LatestUpdatedOn = DateTimeOffset.UtcNow;

        foreach (var removed in document.Items.Where(x => !productIds.Contains(x.ProductId)).ToList())
        {
            document.Items.Remove(removed);
        }

        // Without the cost permission the form has no prices: keep the ones already on the document.
        var canSeeCost = await _backOffice.Can(Permissions.InventoryCost);
        foreach (var line in lines)
        {
            var item = document.Items.FirstOrDefault(x => x.ProductId == line.ProductId);
            if (item == null)
            {
                item = new StockDocumentItem { ProductId = line.ProductId, StockDocument = document };
                document.Items.Add(item);
            }

            item.Quantity = line.Quantity;
            item.UnitCost = document.Type != StockDocumentType.Receipt ? 0 : canSeeCost ? line.UnitCost : item.UnitCost;
            item.Note = Clean(line.Note);
        }

        return Result.Ok();
    }

    /// <summary>Checks a document before it is sent or posted (warehouses still active).</summary>
    private async Task<Result> Validate(StockDocument document)
    {
        var ids = new[] { document.WarehouseId, document.ToWarehouseId ?? 0 };
        var inactive = await _warehouseRepository.Query().Where(x => ids.Contains(x.Id) && !x.IsActive).Select(x => x.Name).FirstOrDefaultAsync();
        if (inactive != null)
        {
            return Result.Fail($"Kho {inactive} đang ngừng dùng.");
        }

        return document.Items.Count == 0 ? Result.Fail("Phiếu chưa có sản phẩm.") : Result.Ok();
    }

    private Task<StockDocument> Load(long id) => _documentRepository.Query()
        .Include(x => x.Items).ThenInclude(x => x.Product)
        .Include(x => x.Warehouse).Include(x => x.ToWarehouse).Include(x => x.Supplier)
        .Include(x => x.CreatedBy).Include(x => x.ApprovedBy).Include(x => x.ReceivedBy).Include(x => x.CancelledBy)
        .AsSplitQuery()
        .FirstOrDefaultAsync(x => x.Id == id);

    private static string Clean(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
