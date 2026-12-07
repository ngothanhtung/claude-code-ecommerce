using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Inventory.Models;

namespace VibeCommerce.Module.Inventory.Data;

public class InventoryCustomModelBuilder : ICustomModelBuilder
{
    public void Build(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Warehouse>().HasData(new Warehouse(1) { Name = "Default warehouse", AddressId = 1, IsActive = true });

        modelBuilder.Entity<Stock>(s =>
        {
            s.HasIndex(x => new { x.WarehouseId, x.ProductId }).IsUnique();
            s.HasIndex(x => x.ProductId);
            s.Property(x => x.AverageCost).HasPrecision(18, 4);
            s.Ignore(x => x.AvailableQuantity);
        });

        modelBuilder.Entity<StockMovement>(m =>
        {
            m.HasIndex(x => new { x.ProductId, x.WarehouseId, x.Id });
            m.HasIndex(x => x.CreatedOn);
            m.HasIndex(x => new { x.SourceType, x.SourceId });
            m.HasIndex(x => x.OrderId);
            m.Property(x => x.UnitCost).HasPrecision(18, 4);
            m.Property(x => x.Value).HasPrecision(18, 4);
            m.Property(x => x.AverageCostAfter).HasPrecision(18, 4);
        });

        modelBuilder.Entity<StockReservation>(r =>
        {
            r.HasIndex(x => new { x.OrderItemId, x.ProductId, x.WarehouseId }).IsUnique();
            r.HasIndex(x => x.OrderId);
            r.HasIndex(x => new { x.ProductId, x.WarehouseId });
        });

        modelBuilder.Entity<ProductComponent>(c =>
        {
            c.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
            c.HasOne(x => x.Component).WithMany().HasForeignKey(x => x.ComponentId).OnDelete(DeleteBehavior.Restrict);
            c.HasIndex(x => new { x.ProductId, x.ComponentId }).IsUnique();
            c.HasIndex(x => x.ComponentId);
        });

        modelBuilder.Entity<Supplier>(s =>
        {
            s.HasIndex(x => x.Code).IsUnique().HasFilter("\"Code\" IS NOT NULL");
        });

        modelBuilder.Entity<StockDocument>(d =>
        {
            d.HasIndex(x => x.Number).IsUnique();
            d.HasIndex(x => new { x.Type, x.Status });
            d.HasIndex(x => x.DocumentDate);
            d.HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            d.HasOne(x => x.ToWarehouse).WithMany().HasForeignKey(x => x.ToWarehouseId).OnDelete(DeleteBehavior.Restrict);
            d.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.Restrict);
            d.HasOne(x => x.ApprovedBy).WithMany().HasForeignKey(x => x.ApprovedById).OnDelete(DeleteBehavior.Restrict);
            d.HasOne(x => x.ReceivedBy).WithMany().HasForeignKey(x => x.ReceivedById).OnDelete(DeleteBehavior.Restrict);
            d.HasOne(x => x.CancelledBy).WithMany().HasForeignKey(x => x.CancelledById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StockDocumentItem>(i =>
        {
            i.HasOne(x => x.StockDocument).WithMany(x => x.Items).HasForeignKey(x => x.StockDocumentId).OnDelete(DeleteBehavior.Cascade);
            i.Property(x => x.UnitCost).HasPrecision(18, 4);
        });

        modelBuilder.Entity<StockCount>(c =>
        {
            c.HasIndex(x => x.Number).IsUnique();
            c.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.Restrict);
            c.HasOne(x => x.CompletedBy).WithMany().HasForeignKey(x => x.CompletedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StockCountItem>(i =>
        {
            i.HasOne(x => x.StockCount).WithMany(x => x.Items).HasForeignKey(x => x.StockCountId).OnDelete(DeleteBehavior.Cascade);
            i.HasIndex(x => new { x.StockCountId, x.ProductId }).IsUnique();
            i.Property(x => x.UnitCost).HasPrecision(18, 4);
        });
    }
}
