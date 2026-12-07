using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Shipments.Models;
using VibeCommerce.Module.Shipments.Services;

namespace VibeCommerce.Module.Shipments.Data;

public class ShipmentCustomModelBuilder : ICustomModelBuilder
{
    public void Build(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Shipment>(s =>
        {
            s.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.Restrict);
            s.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            s.HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            s.HasOne(x => x.Shipper).WithMany().HasForeignKey(x => x.ShipperId).OnDelete(DeleteBehavior.Restrict);
            s.Property(x => x.CarrierId).HasDefaultValue(ShippingCarriers.Manual);
            s.Property(x => x.ShippingCost).HasPrecision(18, 2);
            s.Property(x => x.CodAmount).HasPrecision(18, 2);
            s.HasIndex(x => new { x.CarrierId, x.TrackingNumber });
            s.HasIndex(x => x.Status);
            s.HasIndex(x => new { x.ShipperId, x.Status });
        });

        modelBuilder.Entity<ShipmentEvent>(e =>
        {
            e.HasOne(x => x.Shipment).WithMany(x => x.Events).HasForeignKey(x => x.ShipmentId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.ShipmentId, x.OccurredOn });
        });

        modelBuilder.Entity<ShipmentLocation>(l =>
        {
            l.HasOne(x => x.Shipment).WithMany().HasForeignKey(x => x.ShipmentId).OnDelete(DeleteBehavior.Cascade);
            l.HasIndex(x => new { x.ShipmentId, x.RecordedOn });
        });

        modelBuilder.Entity<AppSetting>().HasData(ShipmentSettings.SeedRows());
    }
}
