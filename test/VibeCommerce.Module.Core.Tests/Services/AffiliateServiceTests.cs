using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;
using MockQueryable.Moq;
using Moq;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using Xunit;

namespace VibeCommerce.Module.Core.Tests.Services;

public class AffiliateServiceTests
{
    private readonly List<Affiliate> _affiliates = [];
    private readonly List<User> _users = [];
    private int _saves;
    private readonly Dictionary<string, string> _settings = [];

    private static void SetId(EntityBaseWithTypedId<long> entity, long id) =>
        typeof(EntityBaseWithTypedId<long>).GetProperty(nameof(EntityBase.Id))!.SetValue(entity, id);

    private AffiliateService CreateService()
    {
        var affiliates = new Mock<IRepository<Affiliate>>();
        affiliates.Setup(r => r.Query()).Returns(() => _affiliates.ToList().BuildMock());
        var users = new Mock<IRepository<User>>();
        users.Setup(r => r.Query()).Returns(() => _users.ToList().BuildMock());
        users.Setup(r => r.SaveChangesAsync()).Callback(() => _saves++).Returns(Task.CompletedTask);
        var clicks = new Mock<IRepository<AffiliateClickStat>>();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(_settings!).Build();
        var shortLinks = new Mock<IRepository<AffiliateShortLink>>();
        shortLinks.Setup(r => r.Query()).Returns(() => new List<AffiliateShortLink>().BuildMock());
        return new AffiliateService(affiliates.Object, users.Object, clicks.Object, shortLinks.Object, configuration);
    }

    private Affiliate Affiliate(long id, string friendlyName = null, bool active = true, bool deleted = false, long? userId = null)
    {
        var affiliate = new Affiliate
        {
            FriendlyUrlName = friendlyName,
            Status = active ? AffiliateStatus.Active : AffiliateStatus.Suspended,
            IsDeleted = deleted,
            UserId = userId
        };
        SetId(affiliate, id);
        _affiliates.Add(affiliate);
        return affiliate;
    }

    private static IQueryCollection Query(params (string Key, string Value)[] values) =>
        new QueryCollection(values.ToDictionary(x => x.Key, x => new StringValues(x.Value), System.StringComparer.OrdinalIgnoreCase));

    [Theory]
    [InlineData("Blog Mẹ Bỉm", "blog-me-bim")]
    [InlineData("  ĐỒNG-HÀNH  ", "dong-hanh")]
    [InlineData("partner_01", "partner_01")]
    [InlineData("--abc--", "abc")]
    [InlineData("!!!", null)]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    public void NormalizeFriendlyName_GivesALowerCaseUrlSafeName(string input, string expected) =>
        Assert.Equal(expected, AffiliateService.NormalizeFriendlyName(input));

    [Fact]
    public void Link_ReadsTheIdFirstThenTheFriendlyName()
    {
        Assert.Equal(new AffiliateLink(12, null), AffiliateLink.Read(Query(("AffiliateID", "12"), ("affiliate", "x"))));
        Assert.Equal(new AffiliateLink(null, "blog-me-bim"), AffiliateLink.Read(Query(("affiliate", "Blog Mẹ Bỉm"))));
        Assert.Null(AffiliateLink.Read(Query(("affiliateid", "-3"))));
        Assert.Null(AffiliateLink.Read(Query(("q", "shoes"))));
    }

    [Fact]
    public async Task FindActive_SkipsInactiveAndDeletedAffiliates()
    {
        Affiliate(1, "active");
        Affiliate(2, "paused", active: false);
        Affiliate(3, "gone", deleted: true);
        var service = CreateService();

        Assert.Equal(1, (await service.FindActive(new AffiliateLink(null, "active")))?.Id);
        Assert.Equal(1, (await service.FindActive(new AffiliateLink(1, null)))?.Id);
        Assert.Null(await service.FindActive(new AffiliateLink(null, "paused")));
        Assert.Null(await service.FindActive(new AffiliateLink(3, null)));
        Assert.Null(await service.FindActive(null));
    }

    private static User Customer(long id, long? affiliateId, DateTimeOffset? assignedOn)
    {
        var user = new User { AffiliateId = affiliateId, AffiliateAssignedOn = assignedOn };
        user.Id = id;
        return user;
    }

    [Fact]
    public async Task AffiliateForOrder_OnlyActiveAffiliatesInsideTheWindowAndNeverTheirOwnAccount()
    {
        Affiliate(1);
        Affiliate(2, active: false);
        Affiliate(3, userId: 7);
        _settings["Affiliates.AttributionDays"] = "30";
        var service = CreateService();
        var now = DateTimeOffset.UtcNow;

        Assert.Equal(1, await service.AffiliateForOrder(Customer(7, 1, now.AddDays(-29))));
        Assert.Null(await service.AffiliateForOrder(Customer(7, 1, now.AddDays(-31))));
        Assert.Null(await service.AffiliateForOrder(Customer(7, 1, null)));
        Assert.Null(await service.AffiliateForOrder(Customer(7, 2, now)));
        Assert.Null(await service.AffiliateForOrder(Customer(7, 3, now)));
        Assert.Null(await service.AffiliateForOrder(Customer(7, null, now)));
    }

    [Fact]
    public async Task AffiliateForOrder_NoWindowKeepsTheReferrerForever()
    {
        Affiliate(1);
        _settings["Affiliates.AttributionDays"] = "0";
        var service = CreateService();

        Assert.Equal(1, await service.AffiliateForOrder(Customer(7, 1, null)));
        Assert.Equal(1, await service.AffiliateForOrder(Customer(7, 1, DateTimeOffset.UtcNow.AddYears(-3))));
    }

    [Fact]
    public async Task AssignToCustomer_TheLastLinkWinsAndRestartsTheWindow()
    {
        Affiliate(1);
        Affiliate(2);
        var earlier = DateTimeOffset.UtcNow.AddDays(-10);
        var user = Customer(7, 1, earlier);
        _users.Add(user);
        var service = CreateService();

        Assert.False(await service.AssignToCustomer(7, 1, earlier));
        Assert.Equal(0, _saves);
        Assert.False(await service.AssignToCustomer(7, 1));
        Assert.True(user.AffiliateAssignedOn > earlier);
        Assert.Equal(1, _saves);
        Assert.True(await service.AssignToCustomer(7, 2));
        Assert.Equal(2, user.AffiliateId);
        Assert.False(await service.AssignToCustomer(99, 2));
    }

    [Fact]
    public async Task AssignToCustomer_AnAffiliateCannotReferItself()
    {
        Affiliate(4, userId: 7);
        var user = Customer(7, null, null);
        _users.Add(user);
        var service = CreateService();

        Assert.False(await service.AssignToCustomer(7, 4));
        Assert.Null(user.AffiliateId);
        Assert.Equal(0, _saves);
    }

    [Theory]
    [InlineData("https://l.facebook.com/l.php?u=x", null, "facebook")]
    [InlineData("https://m.facebook.com/", null, "facebook")]
    [InlineData("https://zalo.me/g/abc", null, "zalo")]
    [InlineData("https://www.tiktok.com/@shop", null, "tiktok")]
    [InlineData("https://youtu.be/xyz", null, "youtube")]
    [InlineData("https://www.myblog.vn/post", null, "myblog.vn")]
    [InlineData("", null, "direct")]
    [InlineData("not a url", null, "direct")]
    [InlineData("https://shop.example.com/cart", null, "direct")]
    [InlineData("https://www.tiktok.com/", "Newsletter_May", "newsletter_may")]
    public void ClickSource_GroupsKnownChannels(string referrer, string utm, string expected) =>
        Assert.Equal(expected, AffiliateService.ClickSource(referrer, utm, "shop.example.com"));

    [Fact]
    public void AppendTo_ReplacesAnyAffiliateParameterAndKeepsTheRest()
    {
        Assert.Equal("/ao?color=red&affiliate=me", AffiliateLink.AppendTo("/ao?affiliateid=4&color=red", "affiliate", "me"));
        Assert.Equal("/?affiliateid=12&utm_source=fb#top", AffiliateLink.AppendTo("/?utm_source=x#top", "affiliateid", "12", "fb"));
        Assert.Equal("https://shop.vn/en/?affiliate=me", AffiliateLink.AppendTo("https://shop.vn/en/", "affiliate", "me"));
    }

    [Theory]
    [InlineData("https://shop.vn/ao-thun?color=red&affiliate=old", "shop.vn", "/ao-thun?color=red")]
    [InlineData("/en/giay?affiliateid=3", null, "/en/giay")]
    [InlineData("https://evil.com/x", "shop.vn", null)]
    [InlineData("https://shop.vn/x", null, null)]
    [InlineData("//evil.com/x", null, null)]
    [InlineData("/\\evil.com", null, null)]
    [InlineData("javascript:alert(1)", "shop.vn", null)]
    [InlineData("", "shop.vn", null)]
    public void NormalizeStorePath_KeepsOnlyStorePages(string input, string host, string expected) =>
        Assert.Equal(expected, AffiliateService.NormalizeStorePath(input, host));

    [Theory]
    [InlineData(" AbC23 ", "abc23")]
    [InlineData("abc-1", null)]
    [InlineData("", null)]
    public void NormalizeShortCode_LettersAndDigitsOnly(string input, string expected) =>
        Assert.Equal(expected, AffiliateService.NormalizeShortCode(input));

    [Fact]
    public void Settings_Window()
    {
        var settings = AffiliateSettings.Defaults();
        var now = DateTimeOffset.UtcNow;
        Assert.True(settings.InWindow(now.AddDays(-30), now));
        Assert.False(settings.InWindow(now.AddDays(-31), now));
        Assert.False(settings.InWindow(null, now));
        Assert.Equal(5, settings.RateFor(null));
        Assert.Equal(8.5m, settings.RateFor(8.5m));
    }
}

public class UserSignedInAffiliateHandlerTests
{
    [Fact]
    public async Task TheGuestsAffiliateMovesToTheAccount()
    {
        var guest = new User { AffiliateId = 5 };
        guest.Id = 30;
        var workContext = new Mock<VibeCommerce.Module.Core.Extensions.IWorkContext>();
        workContext.Setup(x => x.FindGuestUser()).ReturnsAsync(guest);
        var affiliates = new Mock<IAffiliateService>();
        var handler = new VibeCommerce.Module.Core.Events.UserSignedInAffiliateHandler(workContext.Object, affiliates.Object);

        await handler.Handle(new VibeCommerce.Module.Core.Events.UserSignedIn { UserId = 40 }, default);

        affiliates.Verify(x => x.AssignToCustomer(40, 5, It.IsAny<DateTimeOffset?>()), Times.Once);
    }

    [Fact]
    public async Task NothingHappensWithoutAGuestAffiliate()
    {
        var guest = new User();
        guest.Id = 30;
        var workContext = new Mock<VibeCommerce.Module.Core.Extensions.IWorkContext>();
        workContext.Setup(x => x.FindGuestUser()).ReturnsAsync(guest);
        var affiliates = new Mock<IAffiliateService>();
        var handler = new VibeCommerce.Module.Core.Events.UserSignedInAffiliateHandler(workContext.Object, affiliates.Object);

        await handler.Handle(new VibeCommerce.Module.Core.Events.UserSignedIn { UserId = 40 }, default);

        affiliates.Verify(x => x.AssignToCustomer(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<DateTimeOffset?>()), Times.Never);
    }
}
