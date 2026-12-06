using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStoreApi.Controllers;
using VibeCommerce.Module.Core.FrontStoreApi.ViewModels;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Services;
using VibeCommerce.Module.Pricing.Services;

namespace VibeCommerce.Module.Orders.FrontStoreApi.Controllers;

/// <summary>The signed-in shopper's orders.</summary>
[Authorize]
[Route(Prefix + "/orders")]
public class OrdersApiController(IRepository<Order> orderRepository, IWorkContext workContext, ICurrencyService currencyService, IMediaService mediaService, IReturnRequestService returnRequestService, IRewardPointsService rewardPointsService,
    IGiftCardService giftCardService) : StoreApiControllerBase
{
    private readonly IReturnRequestService _returnRequestService = returnRequestService;
    private readonly IRewardPointsService _rewardPointsService = rewardPointsService;
    private readonly IGiftCardService _giftCardService = giftCardService;
    private readonly IRepository<Order> _orderRepository = orderRepository;
    private readonly IWorkContext _workContext = workContext;
    private readonly ICurrencyService _currencyService = currencyService;
    private readonly IMediaService _mediaService = mediaService;

    public class OrderSummaryDto
    {
        public long Id { get; set; }

        public DateTimeOffset CreatedOn { get; set; }

        /// <summary>OrderStatus name: New, PendingPayment, PaymentReceived, Shipping, Complete, Canceled…</summary>
        public string Status { get; set; }

        public decimal OrderTotal { get; set; }

        public string OrderTotalText { get; set; }

        public int ItemCount { get; set; }
    }

    /// <summary>Newest first.</summary>
    [HttpGet]
    public async Task<PagedResult<OrderSummaryDto>> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var user = await _workContext.GetCurrentUser();
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = _orderRepository.Query().Where(x => x.CustomerId == user.Id && x.ParentId == null);
        var total = await query.CountAsync();
        page = Math.Min(Math.Max(page, 1), Math.Max((int)Math.Ceiling(total / (double)pageSize), 1));
        var orders = await query
            .OrderByDescending(x => x.CreatedOn).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new { x.Id, x.CreatedOn, x.OrderStatus, x.OrderTotal, ItemCount = x.OrderItems.Sum(i => i.Quantity) })
            .ToListAsync();
        return new PagedResult<OrderSummaryDto>
        {
            Total = total,
            Page = page,
            PageSize = pageSize,
            Items = [.. orders.Select(x => new OrderSummaryDto
            {
                Id = x.Id,
                CreatedOn = x.CreatedOn,
                Status = x.OrderStatus.ToString(),
                OrderTotal = x.OrderTotal,
                OrderTotalText = _currencyService.FormatCurrency(x.OrderTotal),
                ItemCount = x.ItemCount
            })]
        };
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(long id)
    {
        var user = await _workContext.GetCurrentUser();
        var order = await _orderRepository.Query()
            .Include(x => x.ShippingAddress).ThenInclude(a => a.District)
            .Include(x => x.ShippingAddress).ThenInclude(a => a.StateOrProvince)
            .Include(x => x.ShippingAddress).ThenInclude(a => a.Country)
            .Include(x => x.OrderItems).ThenInclude(i => i.Product).ThenInclude(p => p.ThumbnailImage)
            .Include(x => x.OrderItems).ThenInclude(i => i.Product).ThenInclude(p => p.OptionCombinations).ThenInclude(o => o.Option)
            .FirstOrDefaultAsync(x => x.Id == id && x.CustomerId == user.Id);
        if (order == null)
        {
            return NotFound();
        }

        string Money(decimal value) => _currencyService.FormatCurrency(value);
        var address = order.ShippingAddress;
        var canRequestReturn = await _returnRequestService.CanRequestReturn(order.Id, user.Id);
        var points = await _rewardPointsService.ForOrder(order.Id);
        var giftCards = await _giftCardService.ForOrder(order.Id);
        return Ok(new
        {
            order.Id,
            order.CreatedOn,
            Status = order.OrderStatus.ToString(),
            order.PaymentMethod,
            order.ShippingMethod,
            order.OrderNote,
            order.CouponCode,
            // True: GET orders/{id}/return gives the return form.
            CanRequestReturn = canRequestReturn,
            Totals = new
            {
                order.SubTotal,
                order.DiscountAmount,
                order.ShippingFeeAmount,
                order.TaxAmount,
                order.PaymentFeeAmount,
                // Value of the reward points used, already taken off OrderTotal.
                order.RedeemedRewardPointsAmount,
                // Paid with gift cards (after the points), already taken off OrderTotal.
                order.GiftCardAmount,
                order.OrderTotal,
                SubTotalText = Money(order.SubTotal),
                DiscountAmountText = Money(order.DiscountAmount),
                ShippingFeeAmountText = Money(order.ShippingFeeAmount),
                TaxAmountText = Money(order.TaxAmount),
                PaymentFeeAmountText = Money(order.PaymentFeeAmount),
                RedeemedRewardPointsAmountText = Money(order.RedeemedRewardPointsAmount),
                GiftCardAmountText = Money(order.GiftCardAmount),
                OrderTotalText = Money(order.OrderTotal)
            },
            RewardPoints = new
            {
                RedeemedPoints = order.RedeemedRewardPoints,
                // Points earned once the order reached the store's awarded status (0 before).
                EarnedPoints = points.Earned,
                // Canceled or refunded: earned points taken back, spent points given back.
                EarnedReversed = points.EarnedReversed,
                RedeemedReturned = points.RedeemedReturned
            },
            // Gift cards that paid part of the order; returned = given back (order canceled or refunded).
            GiftCards = giftCards.Select(x => new { x.Code, Amount = x.UsedAmount, AmountText = Money(x.UsedAmount), x.Returned }),
            ShippingAddress = address == null ? null : new
            {
                address.ContactName,
                address.Phone,
                address.AddressLine1,
                address.AddressLine2,
                address.City,
                address.ZipCode,
                DistrictName = address.District?.Name,
                StateOrProvinceName = address.StateOrProvince?.Name,
                CountryName = address.Country?.Name
            },
            Items = order.OrderItems.Select(i => new
            {
                i.ProductId,
                ProductName = i.Product.Name,
                ImageUrl = AbsoluteUrl(_mediaService.GetThumbnailUrl(i.Product.ThumbnailImage)),
                Options = i.Product.OptionCombinations.OrderBy(o => o.SortIndex).Select(o => new { Name = o.Option.Name, o.Value }),
                i.Quantity,
                i.ProductPrice,
                ProductPriceText = Money(i.ProductPrice),
                LineTotal = i.Quantity * i.ProductPrice,
                LineTotalText = Money(i.Quantity * i.ProductPrice),
                // Gift card lines: who the cards are for.
                GiftCardRecipient = GiftCardInfo.Parse(i.GiftCardInfo) is { } info ? info.RecipientName ?? info.RecipientEmail : null
            })
        });
    }
}
