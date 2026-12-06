using Microsoft.EntityFrameworkCore;
using System.Linq;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Pricing.Models;
using VibeCommerce.Module.Pricing.Services;

namespace VibeCommerce.Module.Pricing.Data;

public class PricingCustomModelBuilder : ICustomModelBuilder
{
    public void Build(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Coupon>(b =>
        {
            b.HasOne(cc => cc.CartRule).WithMany(c => c.Coupons).HasForeignKey(x => x.CartRuleId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CartRuleCategory>(b =>
        {
            b.HasKey(cc => new { cc.CartRuleId, cc.CategoryId });
            b.HasOne(cc => cc.CartRule).WithMany(c => c.Categories).HasForeignKey(x => x.CartRuleId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(cc => cc.Category).WithMany().HasForeignKey(x => x.CategoryId);
        });

        modelBuilder.Entity<CartRuleProduct>(b =>
        {
            b.HasKey(cp => new { cp.CartRuleId, cp.ProductId });
            b.HasOne(cp => cp.CartRule).WithMany(p => p.Products).HasForeignKey(x => x.CartRuleId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(cp => cp.Product).WithMany().HasForeignKey(x => x.ProductId);
        });

        modelBuilder.Entity<CartRuleBrand>(b =>
        {
            b.HasKey(cb => new { cb.CartRuleId, cb.BrandId });
            b.HasOne(cb => cb.CartRule).WithMany(c => c.Brands).HasForeignKey(x => x.CartRuleId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(cb => cb.Brand).WithMany().HasForeignKey(x => x.BrandId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CartRuleUsage>(b => b.HasIndex(x => new { x.CartRuleId, x.UserId }));

        modelBuilder.Entity<CartRuleCustomerGroup>(b =>
        {
            b.HasKey(cc => new { cc.CartRuleId, cc.CustomerGroupId });
            b.HasOne(cc => cc.CartRule).WithMany(c => c.CustomerGroups).HasForeignKey(x => x.CartRuleId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(cc => cc.CustomerGroup).WithMany().HasForeignKey(x => x.CustomerGroupId);
        });

        modelBuilder.Entity<RewardPointsHistory>(b =>
        {
            b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.SetNull);
            b.HasIndex(x => new { x.CustomerId, x.CreatedOn });
            b.HasIndex(x => x.OrderId);
        });

        modelBuilder.Entity<GiftCard>(b =>
        {
            b.HasIndex(x => x.Code).IsUnique();
            b.HasIndex(x => x.PurchasedWithOrderId);
        });

        modelBuilder.Entity<GiftCardUsage>(b =>
        {
            b.HasOne(x => x.GiftCard).WithMany(x => x.Usages).HasForeignKey(x => x.GiftCardId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => x.OrderId);
        });

        // Edited on the back-office reward points / gift cards pages, not the common settings page.
        modelBuilder.Entity<AppSetting>().HasData(RewardPointsSettings.Defaults().ToAppSettings()
            .Concat(GiftCardSettings.Defaults().ToAppSettings())
            .Select(x => new AppSetting(x.Key) { Module = "Pricing", IsVisibleInCommonSettingPage = false, Value = x.Value })
            .ToArray());

        modelBuilder.Entity<CatalogRuleCustomerGroup>(b =>
        {
            b.HasKey(cc => new { cc.CatalogRuleId, cc.CustomerGroupId });
            b.HasOne(cc => cc.CatalogRule).WithMany(c => c.CustomerGroups).HasForeignKey(x => x.CatalogRuleId);
            b.HasOne(cc => cc.CustomerGroup).WithMany().HasForeignKey(x => x.CustomerGroupId);
        });
    }
}
