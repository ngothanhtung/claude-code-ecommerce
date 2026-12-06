using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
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

    private static void SetId(EntityBaseWithTypedId<long> entity, long id) =>
        typeof(EntityBaseWithTypedId<long>).GetProperty(nameof(EntityBase.Id))!.SetValue(entity, id);

    private AffiliateService CreateService()
    {
        var affiliates = new Mock<IRepository<Affiliate>>();
        affiliates.Setup(r => r.Query()).Returns(() => _affiliates.ToList().BuildMock());
        var users = new Mock<IRepository<User>>();
        users.Setup(r => r.Query()).Returns(() => _users.ToList().BuildMock());
        users.Setup(r => r.SaveChangesAsync()).Callback(() => _saves++).Returns(Task.CompletedTask);
        return new AffiliateService(affiliates.Object, users.Object);
    }

    private Affiliate Affiliate(long id, string friendlyName = null, bool active = true, bool deleted = false)
    {
        var affiliate = new Affiliate { FriendlyUrlName = friendlyName, IsActive = active, IsDeleted = deleted };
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

    [Fact]
    public async Task ActiveAffiliateId_TagsOrdersOnlyForActiveAffiliates()
    {
        Affiliate(1);
        Affiliate(2, active: false);
        var service = CreateService();

        Assert.Equal(1, await service.ActiveAffiliateId(1));
        Assert.Null(await service.ActiveAffiliateId(2));
        Assert.Null(await service.ActiveAffiliateId(null));
    }

    [Fact]
    public async Task AssignToCustomer_TheLastLinkWins()
    {
        var user = new User { AffiliateId = 1 };
        user.Id = 7;
        _users.Add(user);
        var service = CreateService();

        Assert.False(await service.AssignToCustomer(7, 1));
        Assert.Equal(0, _saves);
        Assert.True(await service.AssignToCustomer(7, 2));
        Assert.Equal(2, user.AffiliateId);
        Assert.Equal(1, _saves);
        Assert.False(await service.AssignToCustomer(99, 2));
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

        affiliates.Verify(x => x.AssignToCustomer(40, 5), Times.Once);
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

        affiliates.Verify(x => x.AssignToCustomer(It.IsAny<long>(), It.IsAny<long>()), Times.Never);
    }
}
