using System;
using System.Globalization;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Pos.Services;

namespace VibeCommerce.Module.Pos.Data;

/// <summary>
/// Reference data of the cash registers, applied by the migrator after the migrations (missing rows only, so running it
/// again changes nothing): the "Khách lẻ" account and the hidden "Pos.*" settings, with Pos.WalkInCustomerId pointing
/// at that account.
/// </summary>
public static class PosSeed
{
    /// <summary>Seeded role "guest" (CoreSeedData).</summary>
    public const long GuestRoleId = 3;

    public const string SettingsModule = "Pos";

    /// <summary>Returns how many rows were added or corrected (0 when everything is in place).</summary>
    public static int Apply(DbContext db)
    {
        var changes = 0;
        var walkIn = db.Set<User>().FirstOrDefault(x => x.NormalizedUserName == WalkInCustomer.NormalizedUserName);
        if (walkIn == null)
        {
            var now = DateTimeOffset.UtcNow;
            walkIn = new User
            {
                UserName = WalkInCustomer.UserName,
                NormalizedUserName = WalkInCustomer.NormalizedUserName,
                UserGuid = Guid.NewGuid(),
                FullName = WalkInCustomer.FullName,
                Email = null,
                NormalizedEmail = null,
                AccountType = AccountType.Customer,
                IsActive = false,
                SecurityStamp = Guid.NewGuid().ToString("N").ToUpperInvariant(),
                ConcurrencyStamp = Guid.NewGuid().ToString(),
                CreatedOn = now,
                LatestUpdatedOn = now
            };
            walkIn.Roles.Add(new UserRole { RoleId = GuestRoleId, User = walkIn });
            db.Add(walkIn);
            db.SaveChanges();
            changes++;
        }

        var defaults = PosSettings.Defaults();
        defaults.WalkInCustomerId = walkIn.Id;
        var existing = db.Set<AppSetting>().Where(x => x.Id.StartsWith(PosSettings.Prefix)).ToDictionary(x => x.Id);
        foreach (var (key, value) in defaults.ToAppSettings())
        {
            if (!existing.TryGetValue(key, out var setting))
            {
                db.Add(new AppSetting(key) { Value = value, Module = SettingsModule, IsVisibleInCommonSettingPage = false });
                changes++;
            }
        }

        // The account may have been recreated (database restored, account removed by hand): point the setting at it.
        var idKey = PosSettings.Prefix + nameof(PosSettings.WalkInCustomerId);
        var idValue = walkIn.Id.ToString(CultureInfo.InvariantCulture);
        if (existing.TryGetValue(idKey, out var idSetting) && idSetting.Value != idValue)
        {
            idSetting.Value = idValue;
            changes++;
        }

        db.SaveChanges();
        return changes;
    }
}
