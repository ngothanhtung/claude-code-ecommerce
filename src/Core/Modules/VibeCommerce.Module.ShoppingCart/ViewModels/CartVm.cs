using System.Collections.Generic;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.ShoppingCart.ViewModels;

public class CartVm(ICurrencyService currencyService)
{
    private readonly ICurrencyService _currencyService = currencyService;

    /// <summary>The entered coupon when it gives a discount.</summary>
    public string CouponCode { get; set; }

    /// <summary>Names of the discounts applied (automatic and coupon), comma-separated.</summary>
    public string DiscountNames { get; set; }

    public decimal SubTotal { get; set; }

    public string SubTotalString { get { return _currencyService.FormatCurrency(SubTotal); } }

    public decimal Discount { get; set; }

    public string DiscountString { get { return _currencyService.FormatCurrency(Discount); } }

    public string CouponValidationErrorMessage { get; set; }

    public decimal SubTotalWithDiscount
    {
        get
        {
            return SubTotal - Discount;
        }
    }

    public string SubTotalWithDiscountString { get { return _currencyService.FormatCurrency(SubTotalWithDiscount); } }

    public IList<CartItemVm> Items { get; set; } = [];

    public bool IsValid
    {
        get
        {
            foreach(var item in Items)
            {
                if (!item.IsProductAvailabeToOrder)
                {
                    return false;
                }

                if(item.ProductStockTrackingIsEnabled && item.ProductStockQuantity < item.Quantity)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
