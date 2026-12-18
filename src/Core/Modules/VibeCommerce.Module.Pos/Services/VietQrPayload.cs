using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace VibeCommerce.Module.Pos.Services;

/// <summary>
/// VietQR payload (NAPAS 247 on the EMVCo merchant-presented QR format) for a bank transfer to one account. The cash
/// register draws the QR code from this text itself, so no outside image service sees the amount or the note.
/// </summary>
public static class VietQrPayload
{
    /// <summary>NAPAS application id (field 38.00).</summary>
    public const string NapasGuid = "A000000727";

    /// <summary>Transfer to an account number (field 38.02).</summary>
    public const string AccountTransferService = "QRIBFTTA";

    /// <summary>Longest transfer note the banks keep (field 62.08).</summary>
    public const int MaxContentLength = 25;

    /// <summary>
    /// Builds the payload: dynamic (point of initiation 12) with <paramref name="amount"/> in whole đồng, or static (11)
    /// without one; <paramref name="content"/> is normalized with <see cref="NormalizeText"/> and left out when empty.
    /// </summary>
    public static string Build(string bankBin, string accountNumber, decimal? amount, string content)
    {
        if (string.IsNullOrWhiteSpace(bankBin) || !bankBin.Trim().All(char.IsAsciiDigit))
        {
            throw new ArgumentException("The bank BIN is a number.", nameof(bankBin));
        }

        if (string.IsNullOrWhiteSpace(accountNumber))
        {
            throw new ArgumentException("The account number is required.", nameof(accountNumber));
        }

        if (amount is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "The amount must be positive.");
        }

        var beneficiary = Field("00", bankBin.Trim()) + Field("01", accountNumber.Trim());
        var payload = new StringBuilder()
            .Append(Field("00", "01"))
            .Append(Field("01", amount.HasValue ? "12" : "11"))
            .Append(Field("38", Field("00", NapasGuid) + Field("01", beneficiary) + Field("02", AccountTransferService)))
            .Append(Field("53", "704"));
        if (amount.HasValue)
        {
            payload.Append(Field("54", decimal.Round(amount.Value, 0, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture)));
        }

        payload.Append(Field("58", "VN"));
        var note = NormalizeText(content, MaxContentLength);
        if (note.Length > 0)
        {
            payload.Append(Field("62", Field("08", note)));
        }

        payload.Append("6304");
        return payload.Append(Crc16(payload.ToString()).ToString("X4", CultureInfo.InvariantCulture)).ToString();
    }

    /// <summary>
    /// Text as banks accept it: diacritics removed (đ → D), upper case, only A–Z, 0–9 and single spaces, cut to
    /// <paramref name="maxLength"/> characters. "Nguyễn Văn A" → "NGUYEN VAN A".
    /// </summary>
    public static string NormalizeText(string text, int maxLength = int.MaxValue)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "";
        }

        var decomposed = text.Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD);
        var result = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var upper = char.ToUpperInvariant(c);
            if (char.IsAsciiLetterUpper(upper) || char.IsAsciiDigit(upper))
            {
                result.Append(upper);
            }
            else if (result.Length > 0 && result[^1] != ' ')
            {
                result.Append(' ');
            }
        }

        var normalized = result.ToString().Trim();
        return normalized.Length <= maxLength ? normalized : normalized[..maxLength].TrimEnd();
    }

    /// <summary>CRC-16/CCITT-FALSE (polynomial 0x1021, initial 0xFFFF) of the ASCII text, as EMVCo field 63 needs.</summary>
    public static ushort Crc16(string text)
    {
        ushort crc = 0xFFFF;
        foreach (var b in Encoding.ASCII.GetBytes(text))
        {
            crc ^= (ushort)(b << 8);
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc & 0x8000) != 0 ? (ushort)((crc << 1) ^ 0x1021) : (ushort)(crc << 1);
            }
        }

        return crc;
    }

    private static string Field(string id, string value)
    {
        if (value.Length > 99)
        {
            throw new ArgumentException($"Field {id} is longer than 99 characters.", nameof(value));
        }

        return id + value.Length.ToString("00", CultureInfo.InvariantCulture) + value;
    }
}

/// <summary>A bank that receives VietQR transfers (NAPAS BIN, NAPAS short code, name shown in the picker).</summary>
public sealed record VietQrBank(string Bin, string Code, string ShortName);

/// <summary>Banks of the VietQR picker (embedded list, Data/vietqr-banks.json).</summary>
public static class VietQrBanks
{
    private static readonly Lazy<IReadOnlyList<VietQrBank>> Banks = new(Load);

    public static IReadOnlyList<VietQrBank> All => Banks.Value;

    public static VietQrBank Find(string bin) => All.FirstOrDefault(x => x.Bin == bin?.Trim());

    private static IReadOnlyList<VietQrBank> Load()
    {
        using var stream = typeof(VietQrBanks).Assembly.GetManifestResourceStream("VibeCommerce.Module.Pos.vietqr-banks.json")
            ?? throw new InvalidOperationException("Embedded resource VibeCommerce.Module.Pos.vietqr-banks.json not found.");
        return JsonSerializer.Deserialize<List<VietQrBank>>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }
}
