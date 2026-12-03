using System;
using System.Security.Cryptography;
using System.Text;

namespace VibeCommerce.Module.PaymentCashfree.Models;

public static class PaymentProviderHelper
{
    public static readonly string CashfreeProviderId = "Cashfree";

    public static string GetToken(string message, string secretKey)
    {
        return Convert.ToBase64String(HMACSHA256.HashData(Encoding.ASCII.GetBytes(secretKey), Encoding.ASCII.GetBytes(message)));
    }
}
