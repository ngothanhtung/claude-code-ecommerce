namespace VibeCommerce.Module.Orders.FrontStoreWeb.ViewModels;

public class GiftCardBalanceVm
{
    public string Code { get; set; }

    public string Error { get; set; }

    /// <summary>Set once a card was found.</summary>
    public string AmountString { get; set; }

    public string RemainingAmountString { get; set; }
}
