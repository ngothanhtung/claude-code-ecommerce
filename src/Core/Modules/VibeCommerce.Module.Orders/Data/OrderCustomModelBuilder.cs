using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Pricing.Models;

namespace VibeCommerce.Module.Orders.Data;

public class OrderCustomModelBuilder : ICustomModelBuilder
{
    public void Build(ModelBuilder modelBuilder)
    {
        // Stock held / taken out for order lines (Inventory module); orders keep their stock history.
        modelBuilder.Entity<VibeCommerce.Module.Inventory.Models.StockReservation>(r =>
        {
            r.HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            r.HasOne<OrderItem>().WithMany().HasForeignKey(x => x.OrderItemId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderAddress>(x =>
        {
            x.HasOne(d => d.District)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);

            x.HasOne(d => d.StateOrProvince)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);

            x.HasOne(d => d.Country)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Order>(u =>
        {
            u.HasOne(x => x.ShippingAddress)
           .WithMany()
           .HasForeignKey(x => x.ShippingAddressId)
           .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Order>(u =>
        {
            u.HasOne(x => x.BillingAddress )
           .WithMany()
           .HasForeignKey(x => x.BillingAddressId )
           .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderHistory>(o =>
        {
            o.HasOne(x => x.CreatedBy)
            .WithMany()
            .HasForeignKey(x => x.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);
        });

        // Affiliates are only soft-deleted: the orders they brought keep pointing at them.
        modelBuilder.Entity<Order>(o =>
        {
            o.HasOne(x => x.Affiliate).WithMany().HasForeignKey(x => x.AffiliateId).OnDelete(DeleteBehavior.Restrict);
            o.HasIndex(x => x.AffiliateId);
        });

        // Orders sold at a cash register hold and take their stock from its warehouse.
        modelBuilder.Entity<Order>(o =>
        {
            o.HasOne<VibeCommerce.Module.Inventory.Models.Warehouse>().WithMany().HasForeignKey(x => x.StockWarehouseId).OnDelete(DeleteBehavior.Restrict);
            o.HasIndex(x => x.StockWarehouseId);
            o.HasIndex(x => x.SalesChannel);
        });

        // One commission per order (plus its adjustments); deleting an order (sample data reset) removes them.
        modelBuilder.Entity<AffiliateCommission>(c =>
        {
            c.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
            c.HasIndex(x => x.OrderId).IsUnique().HasFilter("\"Kind\" = 0");
            c.HasIndex(x => new { x.OrderId, x.Kind });
            c.HasOne(x => x.Affiliate).WithMany().HasForeignKey(x => x.AffiliateId).OnDelete(DeleteBehavior.Restrict);
            c.HasOne<VibeCommerce.Module.Core.Models.User>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            c.HasOne(x => x.Payout).WithMany(x => x.Commissions).HasForeignKey(x => x.PayoutId).OnDelete(DeleteBehavior.SetNull);
            c.Property(x => x.Rate).HasPrecision(5, 2);
            c.HasIndex(x => new { x.AffiliateId, x.Status });
            c.HasIndex(x => new { x.Status, x.EligibleOn });
        });

        modelBuilder.Entity<AffiliateCommissionItem>(i =>
        {
            i.HasOne(x => x.Commission).WithMany(x => x.Items).HasForeignKey(x => x.CommissionId).OnDelete(DeleteBehavior.Cascade);
            i.Property(x => x.Rate).HasPrecision(5, 2);
        });

        modelBuilder.Entity<AffiliateCommissionRule>(r =>
        {
            r.HasIndex(x => new { x.TargetType, x.TargetId }).IsUnique();
            r.Property(x => x.Rate).HasPrecision(5, 2);
        });

        modelBuilder.Entity<AffiliatePayout>(p =>
        {
            p.HasOne(x => x.Affiliate).WithMany().HasForeignKey(x => x.AffiliateId).OnDelete(DeleteBehavior.Restrict);
            p.HasIndex(x => new { x.AffiliateId, x.Status });
        });

        // The reward points ledger lives in Pricing, which cannot see orders: an order deleted keeps its lines.
        modelBuilder.Entity<RewardPointsHistory>()
            .HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.SetNull);

        // Gift cards live in Pricing too: the order that bought a card, and the orders that spent it.
        modelBuilder.Entity<GiftCard>(b =>
        {
            b.HasOne<Order>().WithMany().HasForeignKey(x => x.PurchasedWithOrderId).OnDelete(DeleteBehavior.SetNull);
            b.HasOne<OrderItem>().WithMany().HasForeignKey(x => x.PurchasedWithOrderItemId).OnDelete(DeleteBehavior.SetNull);
        });
        modelBuilder.Entity<GiftCardUsage>()
            .HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ReturnRequest>(r =>
        {
            r.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            r.HasOne(x => x.OrderItem).WithMany().HasForeignKey(x => x.OrderItemId).OnDelete(DeleteBehavior.Restrict);
            r.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            r.HasIndex(x => x.Status);
            r.HasIndex(x => x.CreatedOn);
        });

        // Return requests (Sales > Return requests). Days = 0: no time limit; the mask accepts {ID}, {YYYY}, {YY}, {MM}, {DD}.
        modelBuilder.Entity<AppSetting>().HasData(
            new AppSetting("Orders.ReturnRequestsEnabled") { Module = "Orders", IsVisibleInCommonSettingPage = true, Value = "true" },
            new AppSetting("Orders.ReturnRequestDays") { Module = "Orders", IsVisibleInCommonSettingPage = true, Value = "30" },
            new AppSetting("Orders.ReturnRequestNumberMask") { Module = "Orders", IsVisibleInCommonSettingPage = true, Value = "{ID}" },
            new AppSetting("Orders.ReturnRequestNotifyEmail") { Module = "Orders", IsVisibleInCommonSettingPage = true, Value = "" }
        );
    }
}
