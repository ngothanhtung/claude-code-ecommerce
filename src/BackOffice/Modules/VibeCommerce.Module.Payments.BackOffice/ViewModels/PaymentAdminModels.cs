using System;

namespace VibeCommerce.Module.Payments.BackOffice.ViewModels;

public record PaymentProviderListItem(string Id, string Name, bool IsEnabled, string ConfigureUrl);

public record OrderPaymentItem(
    long Id,
    decimal Amount,
    string AmountString,
    decimal PaymentFee,
    string PaymentFeeString,
    long OrderId,
    string GatewayTransactionId,
    string Status,
    DateTimeOffset CreatedOn);
