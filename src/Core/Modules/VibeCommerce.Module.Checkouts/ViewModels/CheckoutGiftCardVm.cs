using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Checkouts.ViewModels;

public class CheckoutGiftCardVm(ICurrencyService currencyService)
{
    private readonly ICurrencyService _currencyService = currencyService;

    public string Code { get; set; }

    /// <summary>What the card pays on the order.</summary>
    public decimal Amount { get; set; }

    public string AmountString => _currencyService.FormatCurrency(Amount);

    /// <summary>Balance left on the card after the order.</summary>
    public decimal RemainingAfter { get; set; }

    public string RemainingAfterString => _currencyService.FormatCurrency(RemainingAfter);
}
