using Microsoft.EntityFrameworkCore;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.Extensions
{
    public class EFConfigurationDbContext : DbContext
    {
        public EFConfigurationDbContext(DbContextOptions options) : base(options)
        {
        }

        public DbSet<AppSetting> AppSettings { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AppSetting>().ToTable("core_app_settings");
            DatabaseObjectNames.ApplyPrefixes(modelBuilder);
        }
    }
}
