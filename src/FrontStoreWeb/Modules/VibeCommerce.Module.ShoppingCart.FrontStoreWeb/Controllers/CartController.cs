using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStoreWeb.Extensions;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Pricing.Services;
using VibeCommerce.Module.ShoppingCart.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.ShoppingCart.Models;
using VibeCommerce.Module.ShoppingCart.Services;
using VibeCommerce.Module.ShoppingCart.ViewModels;

namespace VibeCommerce.Module.ShoppingCart.FrontStoreWeb.Controllers;

[Area("ShoppingCart")]
[ApiExplorerSettings(IgnoreApi = true)]
public class CartController(
    ICartService cartService,
    IMediaService mediaService,
    IWorkContext workContext,
    ICurrencyService currencyService) : Controller
{
    private readonly ICartService _cartService = cartService;
    private readonly IMediaService _mediaService = mediaService;
    private readonly IWorkContext _workContext = workContext;
    private readonly ICurrencyService _currencyService = currencyService;

    [HttpPost("cart/add-item")]
    public async Task<IActionResult> AddToCart([FromBody] AddToCartModel model)
    {
        var currentUser = await _workContext.GetCurrentUser();
        var result = await _cartService.AddToCart(currentUser.Id, model.ProductId, model.Quantity);
        if (result.Success)
        {
            return RedirectToAction("AddToCartResult", new { productId = model.ProductId });
        }
        else
        {
            return Ok(result);
        }
    }

    [HttpGet("cart/add-item-result")]
    public async Task<IActionResult> AddToCartResult(long productId)
    {
        var currentUser = await _workContext.GetCurrentUser();
        var cart = await _cartService.GetCartDetails(currentUser.Id);

        var model = new AddToCartResultVm(_currencyService)
        {
            CartItemCount = cart.Items.Count,
            CartAmount = cart.SubTotal
        };

        var addedProduct = cart.Items.First(x => x.ProductId == productId);
        model.ProductName = addedProduct.ProductName;
        model.ProductImage = addedProduct.ProductImage;
        model.ProductPrice = addedProduct.ProductPrice;
        model.CalculatedProductPrice = addedProduct.CalculatedProductPrice;
        model.Quantity = addedProduct.Quantity;

        return PartialView(model);
    }

    [HttpGet("cart")]
    public IActionResult Index()
    {
        return View();
    }

    [HttpGet("cart/list")]
    public async Task<IActionResult> List()
    {
        var currentUser = await _workContext.GetCurrentUser();
        var cart = await _cartService.GetCartDetails(currentUser.Id);
        if(cart == null)
        {
            cart = new CartVm(_currencyService);
        }

        return Json(cart);
    }

    [HttpPost("cart/update-item-quantity")]
    public async Task<IActionResult> UpdateQuantity([FromBody] CartQuantityUpdate model)
    {
        var currentUser = await _workContext.GetCurrentUser();
        var result = await _cartService.UpdateQuantity(currentUser.Id, model.CartItemId, model.Quantity);
        if (result.ErrorCode == "not-found")
        {
            return NotFound();
        }

        if (!result.Success)
        {
            return Ok(new { Error = true, Message = result.ErrorMessage });
        }

        return await List();
    }

    [HttpPost("cart/apply-coupon")]
    public async Task<IActionResult> ApplyCoupon([FromBody] ApplyCouponForm model)
    {
        var currentUser = await _workContext.GetCurrentUser();

        var validationResult = await _cartService.ApplyCoupon(currentUser.Id, model.CouponCode);
        if (!validationResult.Succeeded)
        {
            return Json(validationResult);
        }

        return Json(await _cartService.GetCartDetails(currentUser.Id, model.CouponCode));
    }


    /// <summary>Who the gift cards of a gift card line are for; answers with the cart (or an error message).</summary>
    [HttpPost("cart/items/{id:long}/gift-card")]
    public async Task<IActionResult> SaveGiftCard(long id, [FromBody] GiftCardInfo model, [FromServices] IStringLocalizerFactory localizerFactory)
    {
        var currentUser = await _workContext.GetCurrentUser();
        var result = await _cartService.SetGiftCardInfo(currentUser.Id, id, model);
        if (!result.Success)
        {
            var localizer = localizerFactory.Create(null);
            return result.Error switch
            {
                "not-found" or "not-gift-card" => NotFound(),
                "gift-card-sender-email-invalid" => Ok(new { Error = true, Message = localizer["Your email is not valid."].Value }),
                _ => Ok(new { Error = true, Message = localizer["The recipient's email is not valid."].Value })
            };
        }

        return await List();
    }

    [HttpPost("cart/remove-item")]
    public async Task<IActionResult> Remove([FromBody] long itemId, string returnUrl)
    {
        var currentUser = await _workContext.GetCurrentUser();
        if (!await _cartService.RemoveItem(currentUser.Id, itemId))
        {
            return NotFound();
        }

        if (!string.IsNullOrWhiteSpace(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return await List();
    }
}
