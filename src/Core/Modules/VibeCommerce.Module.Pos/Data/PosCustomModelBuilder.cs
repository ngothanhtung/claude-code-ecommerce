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
        });
    }
}
