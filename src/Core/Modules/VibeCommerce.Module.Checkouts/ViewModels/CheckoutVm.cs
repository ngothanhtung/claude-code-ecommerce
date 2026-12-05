using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Checkouts.ViewModels;

public class CheckoutVm(ICurrencyService currencyService)
{
    private readonly ICurrencyService _currencyService = currencyService;

    public Guid Id { get; set; }

    public bool LockedOnCheckout { get; set; }

    public string CouponCode { get; set; }

    public decimal SubTotal { get; set; }

    public string SubTotalString { get { return _currencyService.FormatCurrency(SubTotal); } }

    public decimal Discount { get; set; }

    public string DiscountString { get { return _currencyService.FormatCurrency(Discount); } }

    public string CouponValidationErrorMessage { get; set; }

    public bool IsProductPriceIncludeTax { get; set; }

    public decimal? TaxAmount { get; set; }

    public string OrderNote { get; set; }

    public string TaxAmountString
    {
        get
        {
            return TaxAmount.HasValue ? _currencyService.FormatCurrency(TaxAmount.Value) : "-";
        }
    }

    /// <summary>Shipping fee to pay: the chosen method's price minus <see cref="ShippingDiscount"/>.</summary>
    public decimal? ShippingAmount { get; set; }

    /// <summary>Discount on the shipping fee (shipping discounts), already taken off <see cref="ShippingAmount"/>.</summary>
    public decimal ShippingDiscount { get; set; }

    public string ShippingDiscountString { get { return _currencyService.FormatCurrency(ShippingDiscount); } }

    /// <summary>Names of the discounts applied (automatic and coupon), comma-separated.</summary>
    public string DiscountNames { get; set; }

    public string ShippingAmountString
    {
        get { return ShippingAmount.HasValue ? _currencyService.FormatCurrency(ShippingAmount.Value) : "-"; }
    }

    public decimal SubTotalWithDiscount
    {
        get
        {
            return SubTotal - Discount;
        }
    }

    public decimal SubTotalWithDiscountWithoutTax
    {
        get
        {
            if (IsProductPriceIncludeTax)
            {
                return SubTotalWithDiscount - TaxAmount ?? 0;
            }

            return SubTotalWithDiscount;
        }
    }

    public decimal OrderTotal
    {
        get
        {
            if (IsProductPriceIncludeTax)
            {
                return SubTotal + (ShippingAmount ?? 0) - Discount;
            }

            return SubTotal + (TaxAmount ?? 0) + (ShippingAmount ?? 0) - Discount;
        }
    }

    public string OrderTotalString { get { return _currencyService.FormatCurrency(OrderTotal); } }

    public IList<CheckoutItemVm> Items { get; set; } = [];

    public bool IsValid
    {
        get
        {
            foreach (var item in Items)
            {
                if (!item.IsProductAvailabeToOrder)
                {
                    return false;
                }

                if (item.ProductStockTrackingIsEnabled && item.ProductStockQuantity < item.Quantity)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
