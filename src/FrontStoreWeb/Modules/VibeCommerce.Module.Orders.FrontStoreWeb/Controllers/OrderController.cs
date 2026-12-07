using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Checkouts.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Checkouts.ViewModels;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStoreWeb.Extensions;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Services;
using VibeCommerce.Module.Pricing.Services;
using VibeCommerce.Module.Orders.ViewModels;
using VibeCommerce.Module.Shipments.Services;

namespace VibeCommerce.Module.Orders.FrontStoreWeb.Controllers;

[Area("Orders")]
[Authorize]
public class OrderController(IRepository<Order> orderRepository, IWorkContext workContext, IMediaService mediaService, ICurrencyService currencyService, IReturnRequestService returnRequestService, IRewardPointsService rewardPointsService,
    IGiftCardService giftCardService, IShipmentQueryService shipmentQueries) : Controller
{
    private readonly IShipmentQueryService _shipmentQueries = shipmentQueries;
    private readonly IReturnRequestService _returnRequestService = returnRequestService;
    private readonly IRewardPointsService _rewardPointsService = rewardPointsService;
    private readonly IGiftCardService _giftCardService = giftCardService;
    private readonly IMediaService _mediaService = mediaService;
    private readonly IRepository<Order> _orderRepository = orderRepository;
    private readonly IWorkContext _workContext = workContext;
    private readonly ICurrencyService _currencyService = currencyService;

    [HttpGet("user/orders")]
    public async Task<IActionResult> OrderHistoryList()
    {
        var user = await _workContext.GetCurrentUser();
        var model = await _orderRepository
            .Query()
            .Where(x => x.CustomerId == user.Id && x.ParentId == null)
            .Include(x => x.OrderItems).ThenInclude(x => x.Product).ThenInclude(x => x.ThumbnailImage)
            .Include(x => x.OrderItems).ThenInclude(x => x.Product).ThenInclude(x => x.OptionCombinations).ThenInclude(x => x.Option)
            .OrderByDescending(x => x.CreatedOn).ToListAsync();

         var model2 = model.Select(x => new OrderHistoryListItem(_currencyService)
            {
                Id = x.Id,
                CreatedOn = x.CreatedOn,
                SubTotal = x.SubTotal,
                OrderStatus = x.OrderStatus,
                OrderItems = [.. x.OrderItems.Select(i => new OrderHistoryProductVm
                {
                    ProductId = i.ProductId,
                    ProductName = i.Product.Name,
                    Quantity = i.Quantity,
                    ThumbnailImage = i.Product.ThumbnailImage.FileName,
                    ProductOptions = i.Product.OptionCombinations.Select(o => o.Value)
                })]
         }).ToList();

        foreach (var item in model2)
        {
            foreach (var product in item.OrderItems)
            {
                product.ThumbnailImage = _mediaService.GetMediaUrl(product.ThumbnailImage);
            }
        }

        return View(model2);
    }

    [HttpGet("user/orders/{orderId}")]
    public async Task<IActionResult> OrderDetails(long orderId)
    {
        var user = await _workContext.GetCurrentUser();

        var order = _orderRepository
            .Query()
            .Include(x => x.ShippingAddress).ThenInclude(x => x.District)
            .Include(x => x.ShippingAddress).ThenInclude(x => x.StateOrProvince)
            .Include(x => x.ShippingAddress).ThenInclude(x => x.Country)
            .Include(x => x.OrderItems).ThenInclude(x => x.Product).ThenInclude(x => x.ThumbnailImage)
            .Include(x => x.OrderItems).ThenInclude(x => x.Product).ThenInclude(x => x.OptionCombinations).ThenInclude(x => x.Option)
            .Include(x => x.Customer)
            .FirstOrDefault(x => x.Id == orderId);

        if (order == null)
        {
            return NotFound();
        }

        if (order.CustomerId != user.Id)
        {
            return BadRequest(new { error = "You don't have permission to view this order" });
        }

        var model = new OrderDetailVm(_currencyService)
        {
            Id = order.Id,
            IsMasterOrder = order.IsMasterOrder,
            CreatedOn = order.CreatedOn,
            OrderStatus = (int)order.OrderStatus,
            OrderStatusString = order.OrderStatus.ToString(),
            CustomerId = order.CustomerId,
            CustomerName = order.Customer.FullName,
            CustomerEmail = order.Customer.Email,
            ShippingMethod = order.ShippingMethod,
            PaymentMethod = order.PaymentMethod,
            PaymentFeeAmount = order.PaymentFeeAmount,
            Subtotal = order.SubTotal,
            DiscountAmount = order.DiscountAmount,
            SubTotalWithDiscount = order.SubTotalWithDiscount,
            TaxAmount = order.TaxAmount,
            ShippingAmount = order.ShippingFeeAmount,
            OrderTotal = order.OrderTotal,
            OrderNote = order.OrderNote,
            ShippingAddress = new ShippingAddressVm
            {
                AddressLine1 = order.ShippingAddress.AddressLine1,
                CityName = order.ShippingAddress.City,
                ZipCode = order.ShippingAddress.ZipCode,
                ContactName = order.ShippingAddress.ContactName,
                DistrictName = order.ShippingAddress.District?.Name,
                StateOrProvinceName = order.ShippingAddress.StateOrProvince.Name,
                Phone = order.ShippingAddress.Phone
            },
            OrderItems = [.. order.OrderItems.Select(x => new OrderItemVm(_currencyService)
            {
                Id = x.Id,
                ProductId = x.Product.Id,
                ProductName = x.Product.Name,
                ProductPrice = x.ProductPrice,
                Quantity = x.Quantity,
                DiscountAmount = x.DiscountAmount,
                ProductImage = x.Product.ThumbnailImage.FileName,
                TaxAmount = x.TaxAmount,
                TaxPercent = x.TaxPercent,
                GiftCard = GiftCardInfo.Parse(x.GiftCardInfo),
                VariationOptions = OrderItemVm.GetVariationOption(x.Product)
            })]
        };

        foreach (var item in model.OrderItems)
        {
            item.ProductImage = _mediaService.GetMediaUrl(item.ProductImage);
        }

        model.GiftCardAmount = order.GiftCardAmount;
        model.UsedGiftCards = [.. (await _giftCardService.ForOrder(order.Id))
            .Select(x => new OrderGiftCardUsageVm(x.GiftCardId, x.Code, x.UsedAmount, _currencyService.FormatCurrency(x.UsedAmount), x.Returned))];

        var points = await _rewardPointsService.ForOrder(order.Id);
        model.RedeemedRewardPoints = order.RedeemedRewardPoints;
        model.RedeemedRewardPointsAmount = order.RedeemedRewardPointsAmount;
        model.EarnedRewardPoints = points.Earned;
        model.EarnedRewardPointsReversed = points.EarnedReversed;

        ViewData["CanRequestReturn"] = await _returnRequestService.CanRequestReturn(order.Id, user.Id);
        ViewData["Shipments"] = await _shipmentQueries.GetForCustomer(order.Id, user.Id) ?? [];
        ViewData["MapSettings"] = _shipmentQueries.GetMapSettings();
        return View(model);
    }
}
