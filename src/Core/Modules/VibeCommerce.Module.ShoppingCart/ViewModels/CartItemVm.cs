using System.Collections.Generic;
using System.Linq;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Pricing.Services;

namespace VibeCommerce.Module.ShoppingCart.ViewModels;

public class CartItemVm(ICurrencyService currencyService)
{
    private readonly ICurrencyService _currencyService = currencyService;

    public long Id { get; set; }

    public long ProductId { get; set; }

    public string ProductName { get; set; }

    public string ProductImage { get; set; }

    public CalculatedProductPrice CalculatedProductPrice { get; set; }

    public decimal ProductPrice { get; set; }

    public string ProductPriceString => _currencyService.FormatCurrency(ProductPrice);

    public int ProductStockQuantity { get; set; }

    public bool ProductStockTrackingIsEnabled { get; set; }

    public bool IsProductAvailabeToOrder { get; set; }

    public int Quantity { get; set; }

    /// <summary>The product is a gift card: the line can say who the cards are for.</summary>
    public bool IsGiftCard { get; set; }

    public GiftCardType GiftCardType { get; set; }

    public GiftCardInfo GiftCard { get; set; }

    public decimal Total => Quantity * ProductPrice;

    public string TotalString => _currencyService.FormatCurrency(Total);

    public IEnumerable<ProductVariationOption> VariationOptions { get; set; } = new List<ProductVariationOption>();

    public static IEnumerable<ProductVariationOption> GetVariationOption(Product variation)
    {
        if (variation == null)
        {
            return new List<ProductVariationOption>();
        }

        return variation.OptionCombinations.Select(x => new ProductVariationOption
        {
            OptionName = x.Option.Name,
            Value = x.Value
        });
    }
}
