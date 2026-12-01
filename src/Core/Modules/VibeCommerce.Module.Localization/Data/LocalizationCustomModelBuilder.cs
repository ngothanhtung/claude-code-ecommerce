using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Localization;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Localization.Data
{
    public class LocalizationCustomModelBuilder : ICustomModelBuilder
    {
        public void Build(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Culture>().ToTable("Localization_Culture");
            modelBuilder.Entity<Resource>().ToTable("Localization_Resource");
            modelBuilder.Entity<LocalizedContentProperty>().ToTable("Localization_LocalizedContentProperty");

            // One translation per key and language (the seeder and the admin rely on it).
            modelBuilder.Entity<Resource>().HasIndex(x => new { x.CultureId, x.Key }).IsUnique();

            // vi-VN is the default language (Global.DefaultCultureUI); en-US is the language of the keys in code.
            modelBuilder.Entity<Culture>().HasData(
               new Culture("en-US") { Name = "English", IsEnabled = true },
               new Culture("vi-VN") { Name = "Tiếng Việt", IsEnabled = true }
            );

            modelBuilder.Entity<AppSetting>().HasData(
                new AppSetting("Localization.LocalizedConentEnable") { Module = "Localization", IsVisibleInCommonSettingPage = true, Value = "true" });
        }
    }
}
