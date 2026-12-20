using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;

namespace VibeCommerce.Module.Pos.Services;

/// <summary>
/// Cash register settings (app settings "Pos.*", seeded hidden by the migrator, edited on the back-office POS settings
/// page). Saving goes through AppSetting + the "settings" change notification, so the POS host reads new values at once.
/// </summary>
public sealed class PosSettings
{
    public const string Prefix = "Pos.";

    /// <summary>Default of <see cref="VietQrContentPrefix"/>.</summary>
    public const string DefaultVietQrContentPrefix = "VIBE";

    /// <summary>NAPAS BIN of the bank receiving VietQR transfers (6 digits, e.g. 970436 = Vietcombank).</summary>
    public string VietQrBankBin { get; set; }

    public string VietQrAccountNumber { get; set; }

    /// <summary>Account holder shown to the buyer (upper case without diacritics, as the bank prints it).</summary>
    public string VietQrAccountName { get; set; }

    /// <summary>Start of the transfer note, followed by the order number ("VIBE 1052").</summary>
    public string VietQrContentPrefix { get; set; } = DefaultVietQrContentPrefix;

    public string ReceiptHeader { get; set; }

    public string ReceiptFooter { get; set; }

    public string ReceiptTaxCode { get; set; }

    /// <summary>File name of an image in the media storage printed at the top of the receipt (picked in the image library).</summary>
    public string ReceiptLogo { get; set; }

    /// <summary>
    /// Link printed as a QR code at the bottom of the receipt (order lookup, review form, chat channel…); <c>{orderId}</c>
    /// is replaced by the order number. Empty = no QR code.
    /// </summary>
    public string ReceiptQrUrl { get; set; }

    /// <summary>Service charge of restaurant registers, in % of the bill after discounts (0 = none).</summary>
    public decimal ServiceChargePercent { get; set; }

    /// <summary>Charge it on dine-in bills only (not on takeaway and delivery).</summary>
    public bool ServiceChargeDineInOnly { get; set; } = true;

    /// <summary>Id of the "Khách lẻ" account (written by the migrator; 0 = not seeded yet).</summary>
    public long WalkInCustomerId { get; set; }

    /// <summary>VietQR can be offered: bank and account are set.</summary>
    public bool VietQrConfigured => !string.IsNullOrWhiteSpace(VietQrBankBin) && !string.IsNullOrWhiteSpace(VietQrAccountNumber);

    public static PosSettings Defaults() => new();

    /// <summary>The service charge of a bill of this type: <see cref="ServiceChargePercent"/> of the amount, rounded to <paramref name="decimals"/>.</summary>
    public decimal ServiceCharge(Models.PosTabType type, decimal amount, int decimals)
    {
        if (ServiceChargePercent <= 0 || amount <= 0 || (ServiceChargeDineInOnly && type != Models.PosTabType.DineIn))
        {
            return 0;
        }

        return decimal.Round(amount * ServiceChargePercent / 100m, Math.Clamp(decimals, 0, 4), MidpointRounding.AwayFromZero);
    }

    public const int MaxAccountNumberLength = 19;
    public const int MaxAccountNameLength = 50;
    public const int MaxContentPrefixLength = 12;
    public const int MaxReceiptTextLength = 500;
    public const int MaxTaxCodeLength = 20;
    public const int MaxLogoLength = 450;
    public const int MaxQrUrlLength = 300;
    public const string OrderIdToken = "{orderId}";
    public const decimal MaxServiceChargePercent = 50;

    /// <summary>
    /// What the admin typed, checked and tidied for saving: the bank must be in the VietQR list, bank and account go
    /// together, the account holder and the note prefix become upper case without diacritics ("Nguyễn Văn A" →
    /// "NGUYEN VAN A"). <see cref="WalkInCustomerId"/> is kept from <paramref name="current"/>. Errors are messages for the admin.
    /// </summary>
    public static Result<PosSettings> Clean(PosSettings input, PosSettings current)
    {
        static string Trim(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        input ??= new PosSettings();
        var bin = Trim(input.VietQrBankBin);
        var account = Trim(input.VietQrAccountNumber)?.Replace(" ", "");
        if (bin != null && VietQrBanks.Find(bin) == null)
        {
            return Result.Fail<PosSettings>("Chọn ngân hàng trong danh sách.");
        }

        if ((bin == null) != (account == null))
        {
            return Result.Fail<PosSettings>("Nhập cả ngân hàng và số tài khoản nhận tiền, hoặc để trống cả hai.");
        }

        if (account != null && (account.Length > MaxAccountNumberLength || !account.All(char.IsAsciiLetterOrDigit)))
        {
            return Result.Fail<PosSettings>($"Số tài khoản gồm tối đa {MaxAccountNumberLength} chữ số hoặc chữ cái.");
        }

        var name = VietQrPayload.NormalizeText(input.VietQrAccountName);
        if (name.Length > MaxAccountNameLength)
        {
            return Result.Fail<PosSettings>($"Tên chủ tài khoản dài tối đa {MaxAccountNameLength} ký tự.");
        }

        var prefix = VietQrPayload.NormalizeText(input.VietQrContentPrefix);
        if (prefix.Length > MaxContentPrefixLength)
        {
            return Result.Fail<PosSettings>($"Tiền tố nội dung chuyển khoản dài tối đa {MaxContentPrefixLength} ký tự.");
        }

        var header = Trim(input.ReceiptHeader);
        var footer = Trim(input.ReceiptFooter);
        if (header?.Length > MaxReceiptTextLength || footer?.Length > MaxReceiptTextLength)
        {
            return Result.Fail<PosSettings>($"Dòng đầu và dòng cuối hoá đơn dài tối đa {MaxReceiptTextLength} ký tự.");
        }

        var taxCode = Trim(input.ReceiptTaxCode);
        if (taxCode != null && (taxCode.Length > MaxTaxCodeLength || !taxCode.All(c => char.IsAsciiDigit(c) || c == '-')))
        {
            return Result.Fail<PosSettings>("Mã số thuế chỉ gồm chữ số và dấu gạch ngang.");
        }

        var logo = Trim(input.ReceiptLogo);
        if (logo != null && (logo.Length > MaxLogoLength || logo.IndexOfAny(['/', '\\']) >= 0 || logo.Contains("..")))
        {
            return Result.Fail<PosSettings>("Chọn logo trong thư viện ảnh.");
        }

        var qrUrl = Trim(input.ReceiptQrUrl);
        if (qrUrl != null && (qrUrl.Length > MaxQrUrlLength
            || !Uri.TryCreate(qrUrl.Replace(OrderIdToken, "1"), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)))
        {
            return Result.Fail<PosSettings>($"Đường dẫn mã QR phải là địa chỉ http(s) đầy đủ, dài tối đa {MaxQrUrlLength} ký tự.");
        }

        var serviceCharge = input.ServiceChargePercent;
        if (serviceCharge < 0 || serviceCharge > MaxServiceChargePercent || decimal.Round(serviceCharge, 2) != serviceCharge)
        {
            return Result.Fail<PosSettings>($"Phí phục vụ từ 0 đến {MaxServiceChargePercent}%, tối đa 2 chữ số thập phân.");
        }

        return Result.Ok(new PosSettings
        {
            VietQrBankBin = bin,
            VietQrAccountNumber = account,
            VietQrAccountName = name.Length == 0 ? null : name,
            VietQrContentPrefix = prefix.Length == 0 ? DefaultVietQrContentPrefix : prefix,
            ReceiptHeader = header,
            ReceiptFooter = footer,
            ReceiptTaxCode = taxCode,
            ReceiptLogo = logo,
            ReceiptQrUrl = qrUrl,
            ServiceChargePercent = serviceCharge,
            ServiceChargeDineInOnly = input.ServiceChargeDineInOnly,
            WalkInCustomerId = current?.WalkInCustomerId ?? 0
        });
    }

    public static PosSettings Read(IConfiguration configuration)
    {
        var d = Defaults();
        string Text(string name, string fallback = null)
        {
            var value = configuration[Prefix + name];
            return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        }

        return new PosSettings
        {
            VietQrBankBin = Text(nameof(VietQrBankBin)),
            VietQrAccountNumber = Text(nameof(VietQrAccountNumber)),
            VietQrAccountName = Text(nameof(VietQrAccountName)),
            VietQrContentPrefix = Text(nameof(VietQrContentPrefix), d.VietQrContentPrefix),
            ReceiptHeader = Text(nameof(ReceiptHeader)),
            ReceiptFooter = Text(nameof(ReceiptFooter)),
            ReceiptTaxCode = Text(nameof(ReceiptTaxCode)),
            ReceiptLogo = Text(nameof(ReceiptLogo)),
            ReceiptQrUrl = Text(nameof(ReceiptQrUrl)),
            ServiceChargePercent = decimal.TryParse(Text(nameof(ServiceChargePercent)), NumberStyles.Number, CultureInfo.InvariantCulture, out var charge)
                ? Math.Clamp(charge, 0, MaxServiceChargePercent)
                : d.ServiceChargePercent,
            ServiceChargeDineInOnly = configuration.GetValue(Prefix + nameof(ServiceChargeDineInOnly), d.ServiceChargeDineInOnly),
            WalkInCustomerId = configuration.GetValue(Prefix + nameof(WalkInCustomerId), d.WalkInCustomerId)
        };
    }

    /// <summary>Every setting as app setting rows (empty text = "").</summary>
    public IReadOnlyDictionary<string, string> ToAppSettings() => new Dictionary<string, string>
    {
        [Prefix + nameof(VietQrBankBin)] = VietQrBankBin ?? "",
        [Prefix + nameof(VietQrAccountNumber)] = VietQrAccountNumber ?? "",
        [Prefix + nameof(VietQrAccountName)] = VietQrAccountName ?? "",
        [Prefix + nameof(VietQrContentPrefix)] = VietQrContentPrefix ?? "",
        [Prefix + nameof(ReceiptHeader)] = ReceiptHeader ?? "",
        [Prefix + nameof(ReceiptFooter)] = ReceiptFooter ?? "",
        [Prefix + nameof(ReceiptTaxCode)] = ReceiptTaxCode ?? "",
        [Prefix + nameof(ReceiptLogo)] = ReceiptLogo ?? "",
        [Prefix + nameof(ReceiptQrUrl)] = ReceiptQrUrl ?? "",
        [Prefix + nameof(ServiceChargePercent)] = ServiceChargePercent.ToString(CultureInfo.InvariantCulture),
        [Prefix + nameof(ServiceChargeDineInOnly)] = ServiceChargeDineInOnly ? "true" : "false",
        [Prefix + nameof(WalkInCustomerId)] = WalkInCustomerId.ToString(CultureInfo.InvariantCulture)
    };
}
