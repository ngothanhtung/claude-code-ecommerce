extern alias migrator;

using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Pos.Data;
using VibeCommerce.Module.Pos.Services;
using Xunit;

namespace VibeCommerce.IntegrationTests.Pos;

/// <summary>The migrator's cash register data (the factory already applied it once, like a first deployment).</summary>
[Collection(PosCollection.Name)]
public class PosSeedTests(PosApiFactory factory)
{
    // Injected so the container is migrated and seeded before these tests read it.
    private readonly PosApiFactory _factory = factory;

    private static migrator::VibeCommerce.Migrations.MigrationVibeDbContextFactory Migrator => new();

    [Fact]
    public async Task Running_the_migrator_again_adds_nothing()
    {
        using var db = Migrator.CreateDbContext([]);

        Assert.Equal(0, PosSeed.Apply(db));
        Assert.Equal(1, await db.Set<User>().CountAsync(x => x.NormalizedUserName == WalkInCustomer.NormalizedUserName));
        Assert.Equal(PosSettings.Defaults().ToAppSettings().Count, await db.Set<AppSetting>().CountAsync(x => x.Id.StartsWith(PosSettings.Prefix)));
    }

    [Fact]
    public async Task The_walk_in_customer_is_a_disabled_guest_without_email_and_the_setting_points_at_it()
    {
        using var db = Migrator.CreateDbContext([]);
        var walkIn = await db.Set<User>().Include(x => x.Roles).SingleAsync(x => x.NormalizedUserName == WalkInCustomer.NormalizedUserName);

        Assert.Equal(AccountType.Customer, walkIn.AccountType);
        Assert.False(walkIn.IsActive);
        Assert.Null(walkIn.Email);
        Assert.Equal("Khách lẻ", walkIn.FullName);
        Assert.Equal([PosSeed.GuestRoleId], walkIn.Roles.Select(x => x.RoleId));

        var settings = await db.Set<AppSetting>().Where(x => x.Id.StartsWith(PosSettings.Prefix)).ToListAsync();
        Assert.All(settings, x => Assert.False(x.IsVisibleInCommonSettingPage));
        Assert.Equal(walkIn.Id.ToString(), settings.Single(x => x.Id == "Pos.WalkInCustomerId").Value);
        Assert.Equal(PosSettings.DefaultVietQrContentPrefix, settings.Single(x => x.Id == "Pos.VietQrContentPrefix").Value);
    }

    [Fact]
    public async Task A_stale_walk_in_id_is_corrected()
    {
        using (var db = Migrator.CreateDbContext([]))
        {
            var setting = await db.Set<AppSetting>().SingleAsync(x => x.Id == "Pos.WalkInCustomerId");
            setting.Value = "999999";
            await db.SaveChangesAsync();
            Assert.Equal(1, PosSeed.Apply(db));
        }

        using (var db = Migrator.CreateDbContext([]))
        {
            var walkInId = await db.Set<User>().Where(x => x.NormalizedUserName == WalkInCustomer.NormalizedUserName).Select(x => x.Id).SingleAsync();
            Assert.Equal(walkInId.ToString(), (await db.Set<AppSetting>().SingleAsync(x => x.Id == "Pos.WalkInCustomerId")).Value);
        }
    }
}
