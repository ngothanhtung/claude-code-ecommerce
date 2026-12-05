using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Services;

namespace VibeCommerce.Module.Orders.FrontStoreWeb.Controllers;

/// <summary>The shopper's return requests: the form of a delivered order and the list of sent requests.</summary>
[Area("Orders")]
[Authorize]
public class ReturnRequestController(IReturnRequestService returnRequestService, IWorkContext workContext, IMediaService mediaService, ICurrencyService currencyService) : Controller
{
    private readonly IReturnRequestService _returnRequestService = returnRequestService;
    private readonly IWorkContext _workContext = workContext;
    private readonly IMediaService _mediaService = mediaService;
    private readonly ICurrencyService _currencyService = currencyService;

    [HttpGet("user/orders/{orderId:long}/return")]
    public async Task<IActionResult> Create(long orderId)
    {
        var user = await _workContext.GetCurrentUser();
        return await FormView(orderId, user.Id, new ReturnRequestSubmission { OrderId = orderId }, null);
    }

    [HttpPost("user/orders/{orderId:long}/return")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(long orderId, ReturnRequestSubmission submission)
    {
        var user = await _workContext.GetCurrentUser();
        submission.OrderId = orderId;
        var result = await _returnRequestService.Submit(user.Id, submission);
        if (!result.Success)
        {
            return await FormView(orderId, user.Id, submission, _returnRequestService.Describe(result.Error));
        }

        TempData["ReturnRequestSent"] = string.Join(", ", result.Value.Select(x => "#" + x.CustomNumber));
        return Redirect("~/user/returns");
    }

    [HttpGet("user/returns")]
    public async Task<IActionResult> List()
    {
        var user = await _workContext.GetCurrentUser();
        var requests = await _returnRequestService.GetCustomerRequests(user.Id);
        var model = requests.Select(x => new ReturnRequestListItemVm
        {
            CustomNumber = x.CustomNumber,
            OrderId = x.OrderId,
            ProductName = x.OrderItem.Product.Name,
            ImageUrl = x.OrderItem.Product.ThumbnailImage == null ? null : _mediaService.GetThumbnailUrl(x.OrderItem.Product.ThumbnailImage),
            Options = OptionText(x.OrderItem.Product),
            Quantity = x.Quantity,
            ReasonForReturn = x.ReasonForReturn,
            RequestedAction = x.RequestedAction,
            CustomerComments = x.CustomerComments,
            StatusKey = ReturnRequestService.StatusKey(x.Status),
            IsClosed = x.Status is ReturnRequestStatus.RequestRejected or ReturnRequestStatus.Cancelled,
            CreatedOn = x.CreatedOn
        }).ToList();
        return View(model);
    }

    private async Task<IActionResult> FormView(long orderId, long customerId, ReturnRequestSubmission submission, string error)
    {
        var returnable = await _returnRequestService.GetReturnableOrder(orderId, customerId);
        if (!returnable.Success)
        {
            if (returnable.Error == ResultErrors.NotFound)
            {
                return NotFound();
            }

            // Disabled or no longer returnable: back to the order with the reason.
            TempData["ReturnRequestError"] = _returnRequestService.Describe(returnable.Error);
            return Redirect($"~/user/orders/{orderId}");
        }

        var (order, items, reasons, actions) = returnable.Value;
        return View("Create", new ReturnRequestFormVm
        {
            OrderId = order.Id,
            OrderedOn = order.CreatedOn,
            Items = [.. items.Select(x => new ReturnRequestFormItemVm
            {
                OrderItemId = x.Item.Id,
                ProductName = x.Item.Product.Name,
                ImageUrl = x.Item.Product.ThumbnailImage == null ? null : _mediaService.GetThumbnailUrl(x.Item.Product.ThumbnailImage),
                Options = OptionText(x.Item.Product),
                PriceText = _currencyService.FormatCurrency(x.Item.ProductPrice),
                OrderedQuantity = x.Item.Quantity,
                AvailableQuantity = x.AvailableQuantity
            })],
            Reasons = reasons,
            Actions = actions,
            Submission = submission,
            Error = error
        });
    }

    private static string OptionText(Product product) =>
        string.Join(" · ", product.OptionCombinations.OrderBy(o => o.SortIndex).Select(o => $"{o.Option.Name}: {o.Value}"));
}
