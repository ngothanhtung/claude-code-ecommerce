using System;
using System.Linq;
using VibeCommerce.Module.Pos.Services;
using Xunit;

namespace VibeCommerce.Module.Pos.Tests;

public class VietQrPayloadTests
{
    /// <summary>Published static VietQR of a Techcombank account (vietqr_gen docs; CRC checked with Python's crc_hqx).</summary>
    private const string PublishedStaticSample = "00020101021138540010A00000072701240006970407011096020919960208QRIBFTTA53037045802VN630434A0";

    [Fact]
    public void Crc_is_crc16_ccitt_false()
    {
        Assert.Equal(0x29B1, VietQrPayload.Crc16("123456789"));
    }

    [Fact]
    public void A_static_code_matches_the_published_sample_character_for_character()
    {
        Assert.Equal(PublishedStaticSample, VietQrPayload.Build("970407", "9602091996", null, null));
    }

    [Fact]
    public void A_dynamic_code_carries_amount_and_note_with_a_valid_crc()
    {
        var payload = VietQrPayload.Build("970436", "0011001234567", 360_000m, "VIBE 1052");

        Assert.Equal("00020101021238570010A00000072701270006970436011300110012345670208QRIBFTTA530370454063600005802VN62130809VIBE 10526304CD42", payload);
        Assert.Equal(VietQrPayload.Crc16(payload[..^4]).ToString("X4"), payload[^4..]);
        Assert.Contains("010212", payload);
    }

    [Fact]
    public void The_amount_is_in_whole_dong()
    {
        Assert.Contains("5406360000", VietQrPayload.Build("970436", "0011001234567", 359_999.6m, "x"));
    }

    [Theory]
    [InlineData("Nguyễn Văn A", "NGUYEN VAN A")]
    [InlineData("Đặng Thị Ánh", "DANG THI ANH")]
    [InlineData("  thanh-toán  đơn #1052! ", "THANH TOAN DON 1052")]
    [InlineData(null, "")]
    public void Text_loses_diacritics_and_symbols(string text, string expected)
    {
        Assert.Equal(expected, VietQrPayload.NormalizeText(text));
    }

    [Fact]
    public void The_note_is_cut_to_25_characters()
    {
        var payload = VietQrPayload.Build("970436", "0011001234567", 1000m, "Cửa hàng Vibe thanh toán đơn hàng 1052");

        // The first 25 characters end with a space, which is dropped: 24 are kept.
        Assert.Contains("62280824CUA HANG VIBE THANH TOAN6304", payload);
        Assert.Equal("THANH TOAN DON HANG 10521", VietQrPayload.NormalizeText("Thanh toán đơn hàng 1052123", VietQrPayload.MaxContentLength));
    }

    [Fact]
    public void Missing_or_wrong_bank_data_is_refused()
    {
        Assert.Throws<ArgumentException>(() => VietQrPayload.Build("", "1", 1m, null));
        Assert.Throws<ArgumentException>(() => VietQrPayload.Build("97O436", "1", 1m, null));
        Assert.Throws<ArgumentException>(() => VietQrPayload.Build("970436", " ", 1m, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => VietQrPayload.Build("970436", "1", 0m, null));
    }

    [Fact]
    public void The_embedded_bank_list_loads_with_unique_six_digit_bins()
    {
        Assert.True(VietQrBanks.All.Count > 40);
        Assert.All(VietQrBanks.All, x => Assert.Matches("^[0-9]{6}$", x.Bin));
        Assert.Equal(VietQrBanks.All.Count, VietQrBanks.All.Select(x => x.Bin).Distinct().Count());
        Assert.Equal("Vietcombank", VietQrBanks.Find("970436")!.ShortName);
    }
}
