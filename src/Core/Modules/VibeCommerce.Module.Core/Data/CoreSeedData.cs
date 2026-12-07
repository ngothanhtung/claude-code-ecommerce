using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Core.Data;

public static class CoreSeedData
{
    public static void SeedData(ModelBuilder builder)
    {
        builder.Entity<AppSetting>().HasData(
            new AppSetting("Global.AssetVersion") { Module = "Core", IsVisibleInCommonSettingPage = true, Value = "1.0" },
            new AppSetting("Theme") { Module = "Core", IsVisibleInCommonSettingPage = false, Value = "GreenStore" },
            // Languages are managed on the back-office "Ngôn ngữ" page, not in the common settings.
            new AppSetting("Global.DefaultCultureUI") { Module = "Core", IsVisibleInCommonSettingPage = false, Value = "vi-VN" },
            new AppSetting("Global.DefaultCultureAdminUI") { Module = "Core", IsVisibleInCommonSettingPage = false, Value = "vi-VN" },
            new AppSetting("Global.CurrencyCulture") { Module = "Core", IsVisibleInCommonSettingPage = true, Value = "vi-VN" },
            new AppSetting("Global.CurrencyDecimalPlace") { Module = "Core", IsVisibleInCommonSettingPage = true, Value = "0" },
            new AppSetting("Global.TimeZoneId") { Module = "Core", IsVisibleInCommonSettingPage = true, Value = StoreTime.DefaultTimeZoneId },
            // GA4 measurement id ("G-XXXXXXX"); the storefront loads Google Analytics only when it is set and the shopper accepted cookies.
            new AppSetting("Analytics.GoogleMeasurementId") { Module = "Core", IsVisibleInCommonSettingPage = true, Value = "" }
        );

        // The affiliate program has its own back-office page.
        builder.Entity<AppSetting>().HasData([.. AffiliateSettings.Defaults().ToAppSettings()
            .Select(x => new AppSetting(x.Key) { Module = "Core", IsVisibleInCommonSettingPage = false, Value = x.Value })]);

        builder.Entity<EntityType>().HasData(
            new EntityType("Vendor") { AreaName = "Core", RoutingController = "Vendor", RoutingAction = "VendorDetail", IsMenuable = false }
        );

        builder.Entity<Role>().HasData(
            new Role { Id = 1L, ConcurrencyStamp = "4776a1b2-dbe4-4056-82ec-8bed211d1454", Name = "admin", NormalizedName = "ADMIN", Scope = AccountType.Staff, IsSystem = true, Description = "Full access to the back office." },
            new Role { Id = 2L, ConcurrencyStamp = "00d172be-03a0-4856-8b12-26d63fcf4374", Name = "customer", NormalizedName = "CUSTOMER", Scope = AccountType.Customer, IsSystem = true, Description = "Registered shopper." },
            new Role { Id = 3L, ConcurrencyStamp = "d4754388-8355-4018-b728-218018836817", Name = "guest", NormalizedName = "GUEST", Scope = AccountType.Customer, IsSystem = true, Description = "Anonymous shopper (cart without an account)." },
            new Role { Id = 4L, ConcurrencyStamp = "71f10604-8c4d-4a7d-ac4a-ffefb11cefeb", Name = "vendor", NormalizedName = "VENDOR", Scope = AccountType.Vendor, IsSystem = true, Description = "Vendor user (vendor portal)." },
            new Role { Id = 5L, ConcurrencyStamp = "3f0c6d1e-5a2b-4c7e-9d81-6b2f4e8a1c93", Name = "shipper", NormalizedName = "SHIPPER", Scope = AccountType.Shipper, IsSystem = true, Description = "The shop's delivery person (shipper portal)." }
        );

        builder.Entity<User>().HasData(
            new User { Id = 2L, AccountType = AccountType.Staff, AccessFailedCount = 0, ConcurrencyStamp = "101cd6ae-a8ef-4a37-97fd-04ac2dd630e4", CreatedOn = new DateTimeOffset(new DateTime(2018, 5, 28, 21, 33, 39, 189, DateTimeKind.Unspecified), TimeSpan.Zero), Email = "system@vibecommerce.com", EmailConfirmed = false, FullName = "System User", IsDeleted = true, LockoutEnabled = false, NormalizedEmail = "SYSTEM@VIBECOMMERCE.COM", NormalizedUserName = "SYSTEM@VIBECOMMERCE.COM", PasswordHash = "AQAAAAEAACcQAAAAEAEqSCV8Bpg69irmeg8N86U503jGEAYf75fBuzvL00/mr/FGEsiUqfR0rWBbBUwqtw==", PhoneNumberConfirmed = false, SecurityStamp = "a9565acb-cee6-425f-9833-419a793f5fba", TwoFactorEnabled = false, LatestUpdatedOn = new DateTimeOffset(new DateTime(2018, 5, 28, 21, 33, 39, 189, DateTimeKind.Unspecified), TimeSpan.Zero), UserGuid = new Guid("5f72f83b-7436-4221-869c-1b69b2e23aae"), UserName = "system@vibecommerce.com" },
            new User { Id = 10L, AccountType = AccountType.Staff, AccessFailedCount = 0, ConcurrencyStamp = "c83afcbc-312c-4589-bad7-8686bd4754c0", CreatedOn = new DateTimeOffset(new DateTime(2018, 5, 28, 21, 33, 39, 190, DateTimeKind.Unspecified), TimeSpan.Zero), Email = "admin@vibecommerce.com", EmailConfirmed = false, FullName = "Shop Admin", IsDeleted = false, LockoutEnabled = true, NormalizedEmail = "ADMIN@VIBECOMMERCE.COM", NormalizedUserName = "ADMIN@VIBECOMMERCE.COM", PasswordHash = "AQAAAAEAACcQAAAAEAEqSCV8Bpg69irmeg8N86U503jGEAYf75fBuzvL00/mr/FGEsiUqfR0rWBbBUwqtw==", PhoneNumberConfirmed = false, SecurityStamp = "d6847450-47f0-4c7a-9fed-0c66234bf61f", TwoFactorEnabled = false, LatestUpdatedOn = new DateTimeOffset(new DateTime(2018, 5, 28, 21, 33, 39, 190, DateTimeKind.Unspecified), TimeSpan.Zero), UserGuid = new Guid("ed8210c3-24b0-4823-a744-80078cf12eb4"), UserName = "admin@vibecommerce.com" }
        );

        builder.Entity<UserRole>().HasData(
            new UserRole { UserId = 10, RoleId = 1 }
        );

        builder.Entity<WidgetZone>().HasData(WidgetZoneKeys.Standard);

        builder.Entity<Country>().HasData(
            new Country("VN") { Code3 = "VNM", Name = "Việt Nam", IsBillingEnabled = true, IsShippingEnabled = true, IsCityEnabled = false, IsZipCodeEnabled = false, IsDistrictEnabled = true },
            new Country("US") { Code3 = "USA", Name = "United States", IsBillingEnabled = true, IsShippingEnabled = true, IsCityEnabled = true, IsZipCodeEnabled = true, IsDistrictEnabled = false }
        );

        // Vietnamese provinces/wards use their official code as Id (LocationSeed loads the rest in the migrator).
        builder.Entity<StateOrProvince>().HasData(
            new StateOrProvince(79) { CountryId = "VN", Code = "79", Name = "Hồ Chí Minh", Type = "Thành phố" },
            new StateOrProvince(2) { CountryId = "US", Name = "Washington", Code = "WA" }
        );

        builder.Entity<Address>().HasData(
            new Address(1) { AddressLine1 = "364 Cong Hoa", ContactName = "Tung Ngo", CountryId = "VN", StateOrProvinceId = 79 }
        );
    }
}
