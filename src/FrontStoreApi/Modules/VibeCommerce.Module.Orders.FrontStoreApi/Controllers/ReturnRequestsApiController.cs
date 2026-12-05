using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStoreApi.Controllers;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Services;

namespace VibeCommerce.Module.Orders.FrontStoreApi.Controllers;

/// <summary>
/// Return requests of the signed-in shopper: the return form of a shipped/completed order
/// (<c>GET orders/{id}/return</c>), sending it (<c>POST orders/{id}/return-requests</c>, one request per line)
/// and the list (<c>GET return-requests</c>). Failures: 422 with code <c>returns-disabled</c>,
/// <c>return-not-allowed</c>, <c>return-no-items</c>, <c>return-invalid-quantity</c>, <c>return-invalid-reason</c>,
/// <c>return-invalid-action</c>.
/// </summary>
[Authorize]
public class ReturnRequestsApiController(IReturnRequestService returnRequestService, IWorkContext workContext, IMediaService mediaService, ICurrencyService currencyService) : StoreApiControllerBase
{
    private readonly IReturnRequestService _returnRequestService = returnRequestService;
    private readonly IWorkContext _workContext = workContext;
    private readonly IMediaService _mediaService = mediaService;
    private readonly ICurrencyService _currencyService = currencyService;

    public record OptionDto(string Name, string Value);

    public record ReturnFormItemDto(long OrderItemId, long ProductId, string ProductName, string ImageUrl, IEnumerable<OptionDto> Options, decimal ProductPrice, string ProductPriceText, int OrderedQuantity, int AvailableQuantity);

    public record ReturnFormDto(long OrderId, DateTimeOffset OrderedOn, IList<ReturnFormItemDto> Items, IList<ReturnRequestOption> Reasons, IList<ReturnRequestOption> Actions);

    /// <summary>A sent request; Status = ReturnRequestStatus name (Pending, Received, ReturnAuthorized, ItemsRepaired, ItemsRefunded, RequestRejected, Cancelled).</summary>
    public record ReturnRequestDto(string CustomNumber, long OrderId, long ProductId, string ProductName, string ImageUrl, IEnumerable<OptionDto> Options, int Quantity, string ReasonForReturn, string RequestedAction, string CustomerComments, string Status, DateTimeOffset CreatedOn);

    /// <summary>The return form of an order: lines with the quantity still returnable, reasons and actions (empty list = not asked).</summary>
    [HttpGet(Prefix + "/orders/{id:long}/return")]
    [ProducesResponseType<ReturnFormDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> GetForm(long id)
    {
        var user = await _workContext.GetCurrentUser();
        var result = await _returnRequestService.GetReturnableOrder(id, user.Id);
        if (!result.Success)
        {
            return Fail(result.Error);
        }

        var (order, items, reasons, actions) = result.Value;
        return Ok(new ReturnFormDto(order.Id, order.CreatedOn, [.. items.Select(x => new ReturnFormItemDto(
            x.Item.Id,
            x.Item.ProductId,
            x.Item.Product.Name,
            AbsoluteUrl(_mediaService.GetThumbnailUrl(x.Item.Product.ThumbnailImage)),
            Options(x.Item.Product),
            x.Item.ProductPrice,
            _currencyService.FormatCurrency(x.Item.ProductPrice),
            x.Item.Quantity,
            x.AvailableQuantity))], reasons, actions));
    }

    /// <summary>Sends the return form: one request per line with a quantity; reason/action required when their list is not empty.</summary>
    [HttpPost(Prefix + "/orders/{id:long}/return-requests")]
    [ProducesResponseType<IEnumerable<ReturnRequestDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(long id, [FromBody] ReturnRequestSubmission submission)
    {
        var user = await _workContext.GetCurrentUser();
        submission ??= new ReturnRequestSubmission();
        submission.OrderId = id;
        var result = await _returnRequestService.Submit(user.Id, submission);
        if (!result.Success)
        {
            return Fail(result.Error);
        }

        return StatusCode(StatusCodes.Status201Created, result.Value.Select(ToDto));
    }

    /// <summary>The shopper's return requests, newest first.</summary>
    [HttpGet(Prefix + "/return-requests")]
    public async Task<IEnumerable<ReturnRequestDto>> List()
    {
        var user = await _workContext.GetCurrentUser();
        return (await _returnRequestService.GetCustomerRequests(user.Id)).Select(ToDto);
    }

    private ReturnRequestDto ToDto(ReturnRequest x) => new(
        x.CustomNumber,
        x.OrderId,
        x.OrderItem.ProductId,
        x.OrderItem.Product.Name,
        AbsoluteUrl(_mediaService.GetThumbnailUrl(x.OrderItem.Product.ThumbnailImage)),
        Options(x.OrderItem.Product),
        x.Quantity,
        x.ReasonForReturn,
        x.RequestedAction,
        x.CustomerComments,
        x.Status.ToString(),
        x.CreatedOn);

    private static IEnumerable<OptionDto> Options(Product product) =>
        [.. product.OptionCombinations.OrderBy(o => o.SortIndex).Select(o => new OptionDto(o.Option.Name, o.Value))];

    private IActionResult Fail(string error) =>
        error == ResultErrors.NotFound ? NotFound() : Failure(error, _returnRequestService.Describe(error));
}
