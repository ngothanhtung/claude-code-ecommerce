using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Pos.Models;

namespace VibeCommerce.Module.Pos.BackOffice.Services;

/// <summary>The "Bán tại quầy" section of an order detail: where, when and by whom it was sold, and the cash.</summary>
public record PosOrderSale(
    long OrderId,
    long RegisterId,
    string RegisterCode,
    string RegisterName,
    string WarehouseName,
    long ShiftId,
    string DeviceName,
    long CashierId,
    string CashierName,
    decimal? Tendered,
    decimal? Change,
    int PrintCount,
    Guid ClientSaleId,
    DateTimeOffset CreatedOn);

public interface IPosSaleAdminService
{
    /// <summary>The cash register sale of an order; not found for online orders.</summary>
    Task<Result<PosOrderSale>> GetByOrder(long orderId);
}

public class PosSaleAdminService(IRepository<PosSale> saleRepository) : IPosSaleAdminService
{
    private readonly IRepository<PosSale> _saleRepository = saleRepository;

    public async Task<Result<PosOrderSale>> GetByOrder(long orderId)
    {
        var sale = await _saleRepository.Query()
            .Where(x => x.OrderId == orderId)
            .Select(x => new PosOrderSale(
                x.OrderId,
                x.RegisterId,
                x.Register.Code,
                x.Register.Name,
                x.Register.Warehouse.Name,
                x.ShiftId,
                x.Device.Name,
                x.CashierId,
                x.Cashier.FullName,
                x.Tendered,
                x.Change,
                x.PrintCount,
                x.ClientSaleId,
                x.CreatedOn))
            .FirstOrDefaultAsync();
        return sale == null ? Result.Fail<PosOrderSale>(ResultErrors.NotFound) : Result.Ok(sale);
    }
}
