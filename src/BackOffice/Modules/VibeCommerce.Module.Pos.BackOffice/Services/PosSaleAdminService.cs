using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Pos.Models;
using VibeCommerce.Module.Pos.Services;

namespace VibeCommerce.Module.Pos.BackOffice.Services;

/// <summary>
/// The "Bán tại quầy" section of an order detail: where, when and by whom it was sold, and the cash; for a restaurant bill
/// also its table / order label and guests.
/// </summary>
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
    DateTimeOffset CreatedOn,
    long? TabId = null,
    string TabLabel = null,
    int? Guests = null);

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
            .Select(x => new
            {
                Sale = new PosOrderSale(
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
                x.CreatedOn,
                null,
                null,
                null),
                x.TabId,
                TabType = x.Tab == null ? (PosTabType?)null : x.Tab.Type,
                TableName = x.Tab == null || x.Tab.Table == null ? null : x.Tab.Table.Name,
                Guests = x.Tab == null ? (int?)null : x.Tab.Guests
            })
            .FirstOrDefaultAsync();
        if (sale == null)
        {
            return Result.Fail<PosOrderSale>(ResultErrors.NotFound);
        }

        return Result.Ok(sale.TabType is PosTabType type
            ? sale.Sale with { TabId = sale.TabId, TabLabel = PosTabService.Label(type, sale.TableName, sale.TabId.Value), Guests = sale.Guests }
            : sale.Sale);
    }
}
