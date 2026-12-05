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

        // The reward points ledger lives in Pricing, which cannot see orders: an order deleted keeps its lines.
        modelBuilder.Entity<RewardPointsHistory>()
            .HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.SetNull);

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
