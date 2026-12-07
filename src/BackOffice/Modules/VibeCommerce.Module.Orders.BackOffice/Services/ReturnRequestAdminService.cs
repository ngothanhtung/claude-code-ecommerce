using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.BackOffice.ViewModels;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Services;

namespace VibeCommerce.Module.Orders.BackOffice.Services;

/// <summary>Sales &gt; Return requests (admins only): list, detail, status / returned quantity / notes, the reason and action lists.</summary>
public interface IReturnRequestAdminService
{
    Task<SmartTableResult<ReturnRequestGridItem>> GetGrid(SmartTableParam param);

    Task<Result<ReturnRequestDetail>> Get(long id);

    /// <summary>
    /// Saves status, returned quantity (only up; the increase is received into a warehouse), reason, action
    /// and staff notes; emails the customer when the status changed and <see cref="ReturnRequestForm.NotifyCustomer"/>.
    /// </summary>
    Task<Result> Update(long id, ReturnRequestForm form);

    /// <summary>Emails the customer the current status.</summary>
    Task<Result> Notify(long id);

    Task<Result> Delete(long id);

    IList<ReturnRequestStatusOption> GetStatuses();

    Task<IList<ReturnRequestListOption>> GetReasons();

    Task<ReturnRequestListOption> GetReason(long id);

    Task<long> CreateReason(ReturnRequestListOptionForm form);

    Task<Result> UpdateReason(long id, ReturnRequestListOptionForm form);

    Task<Result> DeleteReason(long id);

    Task<IList<ReturnRequestListOption>> GetActions();

    Task<ReturnRequestListOption> GetAction(long id);

    Task<long> CreateAction(ReturnRequestListOptionForm form);

    Task<Result> UpdateAction(long id, ReturnRequestListOptionForm form);

    Task<Result> DeleteAction(long id);
}

public class ReturnRequestAdminService(
    IRepository<ReturnRequest> returnRequestRepository,
    IRepository<ReturnRequestReason> reasonRepository,
    IRepository<ReturnRequestAction> actionRepository,
    IRepository<Product> productRepository,
    IReturnRequestService returnRequestService,
    ICurrencyService currencyService,
    IMediaService mediaService,
    IAffiliateCommissionService affiliateCommissions,
    IOrderStockService orderStock,
    IBackOfficeContext backOffice) : IReturnRequestAdminService
{
    private readonly IOrderStockService _orderStock = orderStock;
    private readonly IBackOfficeContext _backOffice = backOffice;
    private readonly IAffiliateCommissionService _affiliateCommissions = affiliateCommissions;
    private readonly IRepository<ReturnRequest> _returnRequestRepository = returnRequestRepository;
    private readonly IRepository<ReturnRequestReason> _reasonRepository = reasonRepository;
    private readonly IRepository<ReturnRequestAction> _actionRepository = actionRepository;
    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IReturnRequestService _returnRequestService = returnRequestService;
    private readonly ICurrencyService _currencyService = currencyService;
    private readonly IMediaService _mediaService = mediaService;

    public Task<SmartTableResult<ReturnRequestGridItem>> GetGrid(SmartTableParam param)
    {
        var filter = param.ReadFilter<ReturnRequestGridFilter>();
        var query = _returnRequestRepository.Query();
        if (filter.OrderId.HasValue)
        {
            query = query.Where(x => x.OrderId == filter.OrderId.Value);
        }

        if (filter.Statuses.Count > 0)
        {
            var statuses = filter.Statuses.Select(x => (ReturnRequestStatus)x).ToList();
            query = query.Where(x => statuses.Contains(x.Status));
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().TrimStart('#');
            var number = long.TryParse(term, out var n) ? n : -1;
            var lower = term.ToLower();
            var byText = query.WhereContainsTextInAny(term, x => x.Customer.FullName, x => x.OrderItem.Product.Name).Select(x => x.Id);
            query = query.Where(x => x.OrderId == number || x.CustomNumber.ToLower() == lower || byText.Contains(x.Id));
        }

        query = query.WhereInDateRange(x => x.CreatedOn, filter.Created);
        var result = query.ToSmartTableResult(param, x => new ReturnRequestGridItem
        {
            Id = x.Id,
            CustomNumber = x.CustomNumber,
            OrderId = x.OrderId,
            CustomerId = x.CustomerId,
            CustomerName = x.Customer.FullName,
            ProductId = x.OrderItem.ProductId,
            ProductName = x.OrderItem.Product.Name,
            Quantity = x.Quantity,
            ReturnedQuantity = x.ReturnedQuantity,
            ReasonForReturn = x.ReasonForReturn,
            RequestedAction = x.RequestedAction,
            Status = x.Status.ToString(),
            CreatedOn = x.CreatedOn
        });
        return Task.FromResult(result);
    }

    public async Task<Result<ReturnRequestDetail>> Get(long id)
    {
        var request = await Load(id);
        if (request == null)
        {
            return Result.Fail<ReturnRequestDetail>(ResultErrors.NotFound);
        }

        var item = request.OrderItem;
        return Result.Ok(new ReturnRequestDetail(
            request.Id,
            request.CustomNumber,
            request.OrderId,
            request.Order.OrderStatus.ToString(),
            request.Order.CreatedOn,
            request.CustomerId,
            request.Customer.FullName,
            request.Customer.Email,
            item.ProductId,
            item.Product.Name,
            item.Product.Sku,
            item.Product.ThumbnailImage == null ? null : _mediaService.GetThumbnailUrl(item.Product.ThumbnailImage),
            _currencyService.FormatCurrency(item.ProductPrice),
            item.Quantity,
            request.Quantity,
            request.ReturnedQuantity,
            request.ReasonForReturn,
            request.RequestedAction,
            request.CustomerComments,
            request.StaffNotes,
            request.Status.ToString(),
            request.CreatedOn,
            request.LatestUpdatedOn));
    }

    public async Task<Result> Update(long id, ReturnRequestForm form)
    {
        var request = await Load(id);
        if (request == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (!Enum.IsDefined(typeof(ReturnRequestStatus), form.Status))
        {
            return Result.Fail("Trạng thái không hợp lệ.");
        }

        if (form.ReturnedQuantity < request.ReturnedQuantity)
        {
            return Result.Fail($"Số lượng đã nhận lại không thể giảm (hiện là {request.ReturnedQuantity}).");
        }

        if (form.ReturnedQuantity > request.Quantity)
        {
            return Result.Fail($"Số lượng đã nhận lại không thể vượt quá số lượng yêu cầu trả ({request.Quantity}).");
        }

        var returned = form.ReturnedQuantity - request.ReturnedQuantity;
        var status = (ReturnRequestStatus)form.Status;
        var statusChanged = status != request.Status;
        request.Status = status;
        request.ReturnedQuantity = form.ReturnedQuantity;
        request.ReasonForReturn = Clean(form.ReasonForReturn);
        request.RequestedAction = Clean(form.RequestedAction);
        request.StaffNotes = HtmlContent.SanitizeOrNull(form.StaffNotes);
        request.LatestUpdatedOn = DateTimeOffset.UtcNow;
        if (returned > 0)
        {
            // Units received back go into a warehouse (stock ledger: customer return), saved with the request.
            var received = await _orderStock.Return(request.OrderItemId, returned, form.WarehouseId, request.Id, request.CustomNumber, (await _backOffice.GetUser()).Id);
            if (!received.Success)
            {
                return received;
            }
        }

        await _returnRequestRepository.SaveChangesAsync();
        await _affiliateCommissions.SyncOrder(request.OrderId);

        if (statusChanged && form.NotifyCustomer)
        {
            await _returnRequestService.NotifyStatusChanged(request);
        }

        return Result.Ok();
    }

    public async Task<Result> Notify(long id)
    {
        var request = await Load(id);
        if (request == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (string.IsNullOrWhiteSpace(request.Customer.Email))
        {
            return Result.Fail("Khách hàng không có email.");
        }

        await _returnRequestService.NotifyStatusChanged(request);
        return Result.Ok();
    }

    public async Task<Result> Delete(long id)
    {
        var request = await _returnRequestRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (request == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        _returnRequestRepository.Remove(request);
        await _returnRequestRepository.SaveChangesAsync();
        await _affiliateCommissions.SyncOrder(request.OrderId);
        return Result.Ok();
    }

    public IList<ReturnRequestStatusOption> GetStatuses() =>
        [.. Enum.GetValues<ReturnRequestStatus>().Select(x => new ReturnRequestStatusOption((int)x, x.ToString()))];

    public async Task<IList<ReturnRequestListOption>> GetReasons() =>
        await _reasonRepository.Query().OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name)
            .Select(x => new ReturnRequestListOption(x.Id, x.Name, x.DisplayOrder)).ToListAsync();

    public async Task<ReturnRequestListOption> GetReason(long id) =>
        await _reasonRepository.Query().Where(x => x.Id == id)
            .Select(x => new ReturnRequestListOption(x.Id, x.Name, x.DisplayOrder)).FirstOrDefaultAsync();

    public async Task<long> CreateReason(ReturnRequestListOptionForm form)
    {
        var reason = new ReturnRequestReason { Name = form.Name.Trim(), DisplayOrder = form.DisplayOrder };
        _reasonRepository.Add(reason);
        await _reasonRepository.SaveChangesAsync();
        return reason.Id;
    }

    public async Task<Result> UpdateReason(long id, ReturnRequestListOptionForm form)
    {
        var reason = await _reasonRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (reason == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        reason.Name = form.Name.Trim();
        reason.DisplayOrder = form.DisplayOrder;
        await _reasonRepository.SaveChangesAsync();
        return Result.Ok();
    }

    /// <summary>Requests keep the reason as text, so deleting a choice does not change them.</summary>
    public async Task<Result> DeleteReason(long id)
    {
        var reason = await _reasonRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (reason == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        _reasonRepository.Remove(reason);
        await _reasonRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<IList<ReturnRequestListOption>> GetActions() =>
        await _actionRepository.Query().OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name)
            .Select(x => new ReturnRequestListOption(x.Id, x.Name, x.DisplayOrder)).ToListAsync();

    public async Task<ReturnRequestListOption> GetAction(long id) =>
        await _actionRepository.Query().Where(x => x.Id == id)
            .Select(x => new ReturnRequestListOption(x.Id, x.Name, x.DisplayOrder)).FirstOrDefaultAsync();

    public async Task<long> CreateAction(ReturnRequestListOptionForm form)
    {
        var action = new ReturnRequestAction { Name = form.Name.Trim(), DisplayOrder = form.DisplayOrder };
        _actionRepository.Add(action);
        await _actionRepository.SaveChangesAsync();
        return action.Id;
    }

    public async Task<Result> UpdateAction(long id, ReturnRequestListOptionForm form)
    {
        var action = await _actionRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (action == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        action.Name = form.Name.Trim();
        action.DisplayOrder = form.DisplayOrder;
        await _actionRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> DeleteAction(long id)
    {
        var action = await _actionRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (action == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        _actionRepository.Remove(action);
        await _actionRepository.SaveChangesAsync();
        return Result.Ok();
    }

    private Task<ReturnRequest> Load(long id) =>
        _returnRequestRepository.Query()
            .Include(x => x.Order)
            .Include(x => x.Customer)
            .Include(x => x.OrderItem).ThenInclude(x => x.Product).ThenInclude(x => x.ThumbnailImage)
            .FirstOrDefaultAsync(x => x.Id == id);

    private static string Clean(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
