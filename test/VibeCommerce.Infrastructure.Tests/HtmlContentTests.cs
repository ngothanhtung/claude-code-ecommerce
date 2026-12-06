using VibeCommerce.Infrastructure.Web;
using Xunit;

namespace VibeCommerce.Infrastructure.Tests;

public class HtmlContentTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("<p></p>")]
    [InlineData("<p> </p><p>&nbsp;</p>")]
    [InlineData("<script>alert(1)</script>")]
    public void SanitizeOrNull_NothingToShow_IsNull(string html)
    {
        Assert.Null(HtmlContent.SanitizeOrNull(html));
    }

    [Fact]
    public void SanitizeOrNull_KeepsFormattingAndDropsScript()
    {
        var clean = HtmlContent.SanitizeOrNull("<p onclick=\"x()\"><strong>Đã</strong> gọi khách<script>alert(1)</script></p><ul><li><p>Kho</p></li></ul>");

        Assert.Equal("<p><strong>Đã</strong> gọi khách</p><ul><li><p>Kho</p></li></ul>", clean);
    }

    [Fact]
    public void SanitizeOrNull_ImageOnly_IsKept()
    {
        Assert.Equal("<p><img src=\"https://example.com/a.png\"></p>", HtmlContent.SanitizeOrNull("<p><img src=\"https://example.com/a.png\"></p>"));
    }
}
