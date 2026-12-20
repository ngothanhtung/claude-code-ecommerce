using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Pos.Models;

namespace VibeCommerce.Module.Pos.Data;

public class PosCustomModelBuilder : ICustomModelBuilder
{
    public void Build(ModelBuilder modelBuilder)
    {
        // Explicit names: the convention would repeat the module ("pos_pos_registers").
        modelBuilder.Entity<PosRegister>(r =>
        {
            r.ToTable("pos_registers");
            // Codes are stored upper-case, so a plain unique index makes them unique without regard to case.
            r.HasIndex(x => x.Code).IsUnique();
            r.HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PosDevice>(d =>
        {
            d.ToTable("pos_devices");
            d.HasOne(x => x.Register).WithMany().HasForeignKey(x => x.RegisterId).OnDelete(DeleteBehavior.Restrict);
            d.HasOne(x => x.PairedBy).WithMany().HasForeignKey(x => x.PairedById).OnDelete(DeleteBehavior.Restrict);
            d.HasOne(x => x.RevokedBy).WithMany().HasForeignKey(x => x.RevokedById).OnDelete(DeleteBehavior.Restrict);
            d.HasIndex(x => x.RegisterId);
            d.Ignore(x => x.IsRevoked);
        });

        modelBuilder.Entity<PosPairingCode>(c =>
        {
            c.ToTable("pos_pairing_codes");
            c.HasOne(x => x.Register).WithMany().HasForeignKey(x => x.RegisterId).OnDelete(DeleteBehavior.Cascade);
            c.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.Restrict);
            c.HasIndex(x => x.CodeHash);
            c.HasIndex(x => x.RegisterId);
        });

        modelBuilder.Entity<PosShift>(s =>
        {
            s.ToTable("pos_shifts");
            s.HasOne(x => x.Register).WithMany().HasForeignKey(x => x.RegisterId).OnDelete(DeleteBehavior.Restrict);
            s.HasOne(x => x.Cashier).WithMany().HasForeignKey(x => x.CashierId).OnDelete(DeleteBehavior.Restrict);
            s.HasOne(x => x.ClosedBy).WithMany().HasForeignKey(x => x.ClosedById).OnDelete(DeleteBehavior.Restrict);
            // One open shift per register.
            s.HasIndex(x => x.RegisterId).IsUnique().HasFilter($"\"Status\" = {(int)PosShiftStatus.Open}");
            s.HasIndex(x => new { x.RegisterId, x.OpenedOn });
            s.HasIndex(x => x.OpenedOn);
            s.Property(x => x.OpeningCash).HasPrecision(18, 2);
            s.Property(x => x.ExpectedCash).HasPrecision(18, 2);
            s.Property(x => x.CountedCash).HasPrecision(18, 2);
            s.Property(x => x.Difference).HasPrecision(18, 2);
        });

        modelBuilder.Entity<PosCashMovement>(m =>
        {
            m.ToTable("pos_cash_movements");
            m.HasOne(x => x.Shift).WithMany(x => x.CashMovements).HasForeignKey(x => x.ShiftId).OnDelete(DeleteBehavior.Restrict);
            m.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            m.HasIndex(x => x.ShiftId);
            m.Property(x => x.Amount).HasPrecision(18, 2);
        });

        modelBuilder.Entity<PosSale>(s =>
        {
            s.ToTable("pos_sales");
            s.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            s.HasOne(x => x.Register).WithMany().HasForeignKey(x => x.RegisterId).OnDelete(DeleteBehavior.Restrict);
            s.HasOne(x => x.Shift).WithMany().HasForeignKey(x => x.ShiftId).OnDelete(DeleteBehavior.Restrict);
            s.HasOne(x => x.Device).WithMany().HasForeignKey(x => x.DeviceId).OnDelete(DeleteBehavior.Restrict);
            s.HasOne(x => x.Cashier).WithMany().HasForeignKey(x => x.CashierId).OnDelete(DeleteBehavior.Restrict);
            s.HasIndex(x => x.OrderId).IsUnique();
            s.HasIndex(x => new { x.RegisterId, x.ClientSaleId }).IsUnique();
            s.HasIndex(x => x.ShiftId);
            s.Property(x => x.Tendered).HasPrecision(18, 2);
            s.Property(x => x.Change).HasPrecision(18, 2);
            s.HasOne(x => x.Tab).WithMany().HasForeignKey(x => x.TabId).OnDelete(DeleteBehavior.Restrict);
            s.HasIndex(x => x.TabId);
        });

        BuildRestaurant(modelBuilder);
    }

    private static void BuildRestaurant(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PosTableArea>(a =>
        {
            a.ToTable("pos_table_areas");
            a.HasOne(x => x.Register).WithMany().HasForeignKey(x => x.RegisterId).OnDelete(DeleteBehavior.Restrict);
            a.HasIndex(x => x.RegisterId);
        });

        modelBuilder.Entity<PosTable>(t =>
        {
            t.ToTable("pos_tables");
            t.HasOne(x => x.Register).WithMany().HasForeignKey(x => x.RegisterId).OnDelete(DeleteBehavior.Restrict);
            // Deleting an area keeps its tables (without area).
            t.HasOne(x => x.Area).WithMany().HasForeignKey(x => x.AreaId).OnDelete(DeleteBehavior.SetNull);
            t.HasIndex(x => x.RegisterId);
        });

        modelBuilder.Entity<PosTab>(t =>
        {
            t.ToTable("pos_tabs");
            t.HasOne(x => x.Register).WithMany().HasForeignKey(x => x.RegisterId).OnDelete(DeleteBehavior.Restrict);
            t.HasOne(x => x.Table).WithMany().HasForeignKey(x => x.TableId).OnDelete(DeleteBehavior.Restrict);
            t.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            t.HasOne(x => x.OpenedBy).WithMany().HasForeignKey(x => x.OpenedById).OnDelete(DeleteBehavior.Restrict);
            t.HasOne(x => x.ClosedBy).WithMany().HasForeignKey(x => x.ClosedById).OnDelete(DeleteBehavior.Restrict);
            t.HasOne(x => x.MergedInto).WithMany().HasForeignKey(x => x.MergedIntoTabId).OnDelete(DeleteBehavior.Restrict);
            // One open tab per table.
            t.HasIndex(x => x.TableId).IsUnique().HasFilter($"\"Status\" = {(int)PosTabStatus.Open}");
            t.HasIndex(x => new { x.RegisterId, x.Status });
        });

        modelBuilder.Entity<PosTabLine>(l =>
        {
            l.ToTable("pos_tab_lines");
            l.HasOne(x => x.Tab).WithMany(x => x.Lines).HasForeignKey(x => x.TabId).OnDelete(DeleteBehavior.Restrict);
            l.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
            l.HasOne(x => x.Station).WithMany().HasForeignKey(x => x.StationId).OnDelete(DeleteBehavior.SetNull);
            l.HasOne(x => x.SentBy).WithMany().HasForeignKey(x => x.SentById).OnDelete(DeleteBehavior.Restrict);
            l.Property(x => x.UnitPrice).HasPrecision(18, 2);
            l.HasIndex(x => new { x.TabId, x.BatchId });
        });

        modelBuilder.Entity<PosKitchenStation>(s => s.ToTable("pos_kitchen_stations"));

        modelBuilder.Entity<PosKitchenStationCategory>(c =>
        {
            c.ToTable("pos_kitchen_station_categories");
            c.HasOne(x => x.Station).WithMany(x => x.Categories).HasForeignKey(x => x.StationId).OnDelete(DeleteBehavior.Cascade);
            c.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Cascade);
            c.HasIndex(x => new { x.StationId, x.CategoryId }).IsUnique();
        });

        modelBuilder.Entity<PosKitchenTicket>(k =>
        {
            k.ToTable("pos_kitchen_tickets");
            k.HasOne(x => x.Register).WithMany().HasForeignKey(x => x.RegisterId).OnDelete(DeleteBehavior.Restrict);
            k.HasOne(x => x.Tab).WithMany().HasForeignKey(x => x.TabId).OnDelete(DeleteBehavior.Restrict);
            k.HasOne(x => x.Station).WithMany().HasForeignKey(x => x.StationId).OnDelete(DeleteBehavior.SetNull);
            k.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.Restrict);
            k.HasIndex(x => x.TabId);
        });

        modelBuilder.Entity<PosModifierGroup>(g => g.ToTable("pos_modifier_groups"));

        modelBuilder.Entity<PosModifierOption>(o =>
        {
            o.ToTable("pos_modifier_options");
            o.HasOne(x => x.Group).WithMany(x => x.Options).HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Cascade);
            // An add-on product that is deleted leaves the option free of charge.
            o.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.SetNull);
            o.HasIndex(x => x.GroupId);
        });

        modelBuilder.Entity<PosModifierGroupCategory>(c =>
        {
            c.ToTable("pos_modifier_group_categories");
            c.HasOne(x => x.Group).WithMany(x => x.Categories).HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Cascade);
            c.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Cascade);
            c.HasIndex(x => new { x.GroupId, x.CategoryId }).IsUnique();
        });

        modelBuilder.Entity<PosModifierGroupProduct>(p =>
        {
            p.ToTable("pos_modifier_group_products");
            p.HasOne(x => x.Group).WithMany(x => x.Products).HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Cascade);
            p.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
            p.HasIndex(x => new { x.GroupId, x.ProductId }).IsUnique();
        });
    }
}
