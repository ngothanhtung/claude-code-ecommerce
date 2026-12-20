using VibeCommerce.Module.Pos.Services;
using Xunit;

namespace VibeCommerce.Module.Pos.Tests;

public class PosSettingsTests
{
    private static PosSettings Input(string bin = "970436", string account = "0123456789", string name = "Nguyễn Văn A") => new()
    {
        VietQrBankBin = bin,
        VietQrAccountNumber = account,
        VietQrAccountName = name,
        VietQrContentPrefix = "  vibe shop ",
        ReceiptHeader = "  CỬA HÀNG VIBE  ",
        ReceiptFooter = "",
        ReceiptTaxCode = "0312345678-001"
    };

    [Fact]
    public void The_account_holder_and_prefix_are_saved_in_upper_case_without_diacritics()
    {
        var result = PosSettings.Clean(Input(), new PosSettings { WalkInCustomerId = 42 });

        Assert.True(result.Success, result.Error);
        Assert.Equal("NGUYEN VAN A", result.Value.VietQrAccountName);
        Assert.Equal("VIBE SHOP", result.Value.VietQrContentPrefix);
        Assert.Equal("CỬA HÀNG VIBE", result.Value.ReceiptHeader);
        Assert.Null(result.Value.ReceiptFooter);
        Assert.Equal(42, result.Value.WalkInCustomerId);
        Assert.True(result.Value.VietQrConfigured);
    }

    [Fact]
    public void Clearing_the_bank_and_account_turns_VietQr_off()
    {
        var result = PosSettings.Clean(Input(bin: " ", account: null, name: null), null);

        Assert.True(result.Success, result.Error);
        Assert.False(result.Value.VietQrConfigured);
        Assert.Null(result.Value.VietQrAccountName);
    }

    [Theory]
    [InlineData("999999", "0123456789", "Chọn ngân hàng")]
    [InlineData("970436", null, "cả ngân hàng và số tài khoản")]
    [InlineData(null, "0123456789", "cả ngân hàng và số tài khoản")]
    [InlineData("970436", "0123-456", "Số tài khoản")]
    [InlineData("970436", "01234567890123456789", "Số tài khoản")]
    public void A_bad_account_is_refused(string bin, string account, string message)
    {
        var result = PosSettings.Clean(Input(bin, account), null);

        Assert.False(result.Success);
        Assert.Contains(message, result.Error);
    }

    [Fact]
    public void A_bad_tax_code_or_long_prefix_is_refused()
    {
        var input = Input();
        input.ReceiptTaxCode = "MST 0312";
        Assert.False(PosSettings.Clean(input, null).Success);

        input = Input();
        input.VietQrContentPrefix = "CUA HANG VIBE QUAN 1";
        Assert.Contains("Tiền tố", PosSettings.Clean(input, null).Error);
    }

    [Fact]
    public void An_empty_prefix_falls_back_to_the_default() =>
        Assert.Equal(PosSettings.DefaultVietQrContentPrefix, PosSettings.Clean(new PosSettings { VietQrContentPrefix = " " }, null).Value.VietQrContentPrefix);

    [Fact]
    public void The_receipt_logo_is_a_library_file_name_and_the_qr_link_an_http_address()
    {
        var input = Input();
        input.ReceiptLogo = " logo-cua-hang.png ";
        input.ReceiptQrUrl = " https://vibe.vn/tra-cuu?don={orderId} ";
        var result = PosSettings.Clean(input, null);

        Assert.True(result.Success, result.Error);
        Assert.Equal("logo-cua-hang.png", result.Value.ReceiptLogo);
        Assert.Equal("https://vibe.vn/tra-cuu?don={orderId}", result.Value.ReceiptQrUrl);
    }

    [Theory]
    [InlineData("../secret.png", null, "logo")]
    [InlineData("images/logo.png", null, "logo")]
    [InlineData(null, "vibe.vn/tra-cuu", "mã QR")]
    [InlineData(null, "javascript:alert(1)", "mã QR")]
    [InlineData(null, "ftp://vibe.vn/{orderId}", "mã QR")]
    public void A_bad_logo_or_qr_link_is_refused(string logo, string qrUrl, string message)
    {
        var input = Input();
        input.ReceiptLogo = logo;
        input.ReceiptQrUrl = qrUrl;
        var result = PosSettings.Clean(input, null);

        Assert.False(result.Success);
        Assert.Contains(message, result.Error);
    }

    [Theory]
    [InlineData(5, true, Models.PosTabType.DineIn, 123_456, 6_173)]
    [InlineData(5, true, Models.PosTabType.Takeaway, 123_456, 0)]
    [InlineData(5, false, Models.PosTabType.Delivery, 123_456, 6_173)]
    [InlineData(0, false, Models.PosTabType.DineIn, 123_456, 0)]
    [InlineData(10, true, Models.PosTabType.DineIn, 0, 0)]
    public void The_service_charge_is_a_rounded_share_of_the_bill(decimal percent, bool dineInOnly, Models.PosTabType type, decimal amount, decimal expected)
    {
        var settings = new PosSettings { ServiceChargePercent = percent, ServiceChargeDineInOnly = dineInOnly };

        Assert.Equal(expected, settings.ServiceCharge(type, amount, 0));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(50.5)]
    [InlineData(5.125)]
    public void A_service_charge_outside_0_to_50_percent_or_with_more_than_2_decimals_is_refused(decimal percent)
    {
        var input = Input();
        input.ServiceChargePercent = percent;

        Assert.False(PosSettings.Clean(input, new PosSettings()).Success);
    }
}
