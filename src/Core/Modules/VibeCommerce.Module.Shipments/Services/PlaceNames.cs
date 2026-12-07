using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace VibeCommerce.Module.Shipments.Services;

/// <summary>Matching Vietnamese place names across catalogues ("Thành phố Hồ Chí Minh" = "TP. Hồ Chí Minh" = "ho chi minh").</summary>
public static partial class PlaceNames
{
    /// <summary>Lower case, without accents, without the unit prefix (tỉnh, thành phố, phường, xã, đặc khu, thị trấn…) and punctuation.</summary>
    public static string Normalize(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "";
        }

        var text = RemoveAccents(name.Trim().ToLowerInvariant());
        text = Punctuation().Replace(text, " ");
        text = Spaces().Replace(text, " ").Trim();
        foreach (var prefix in Prefixes)
        {
            if (text.StartsWith(prefix + " ", System.StringComparison.Ordinal))
            {
                text = text[(prefix.Length + 1)..];
                break;
            }
        }

        // "Phường 01" = "Phường 1".
        return LeadingZero().Replace(text, "$1");
    }

    private static readonly string[] Prefixes = ["thanh pho", "tp", "tinh", "phuong", "xa", "dac khu", "thi tran", "quan", "huyen", "thi xa", "p", "x"];

    public static string RemoveAccents(string text)
    {
        var normalized = text.Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var c in normalized.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark))
        {
            builder.Append(c);
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex Punctuation();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"\b0+(\d)")]
    private static partial Regex LeadingZero();
}
