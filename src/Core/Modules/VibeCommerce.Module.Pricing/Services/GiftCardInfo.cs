using System.Net.Mail;
using VibeCommerce.Infrastructure.Json;

namespace VibeCommerce.Module.Pricing.Services;

/// <summary>
/// Who a bought gift card is for, entered on the cart line of a gift card product and copied to the checkout and order
/// lines (JSON). Empty values default to the buyer when the cards are created.
/// </summary>
public class GiftCardInfo
{
    public string RecipientName { get; set; }

    public string RecipientEmail { get; set; }

    public string SenderName { get; set; }

    public string SenderEmail { get; set; }

    public string Message { get; set; }

    public bool IsEmpty =>
        string.IsNullOrEmpty(RecipientName) && string.IsNullOrEmpty(RecipientEmail) && string.IsNullOrEmpty(SenderName)
        && string.IsNullOrEmpty(SenderEmail) && string.IsNullOrEmpty(Message);

    /// <summary>Trimmed copy with the stored lengths; null when nothing is set.</summary>
    public GiftCardInfo Normalize()
    {
        var info = new GiftCardInfo
        {
            RecipientName = Clean(RecipientName, 450),
            RecipientEmail = Clean(RecipientEmail, 450),
            SenderName = Clean(SenderName, 450),
            SenderEmail = Clean(SenderEmail, 450),
            Message = Clean(Message, 2000)
        };
        return info.IsEmpty ? null : info;
    }

    /// <summary>Error code when an email is not valid (gift-card-recipient-email-invalid / gift-card-sender-email-invalid), else null.</summary>
    public string Validate()
    {
        if (!string.IsNullOrEmpty(RecipientEmail) && !IsEmail(RecipientEmail))
        {
            return "gift-card-recipient-email-invalid";
        }

        if (!string.IsNullOrEmpty(SenderEmail) && !IsEmail(SenderEmail))
        {
            return "gift-card-sender-email-invalid";
        }

        return null;
    }

    public static GiftCardInfo Parse(string json) => string.IsNullOrWhiteSpace(json) ? null : VibeJson.Deserialize<GiftCardInfo>(json);

    public static string ToJson(GiftCardInfo info) => info?.Normalize() is { } normalized ? VibeJson.Serialize(normalized) : null;

    private static bool IsEmail(string value) => MailAddress.TryCreate(value, out var address) && address.Address == value && value.Contains('.');

    private static string Clean(string value, int max)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed.Length > max ? trimmed[..max] : trimmed;
    }
}
