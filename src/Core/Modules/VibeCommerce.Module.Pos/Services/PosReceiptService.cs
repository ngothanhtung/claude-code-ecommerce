using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Payments.Models;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Pos.Models;

namespace VibeCommerce.Module.Pos.Services;

/// <summary>A receipt line: <see cref="UnitPrice"/> × <see cref="Quantity"/> = <see cref="Total"/>, before <see cref="Discount"/>.</summary>
public record PosReceiptLine(long ProductId, string Name, string Sku, int Quantity, decimal UnitPrice, decimal Discount, decimal Total);

/// <summary>
/// What the register prints (spec "Dữ liệu hoá đơn"). The store block is the register's warehouse (name, address, phone)
/// under the receipt header of the POS settings. <see cref="SoldOn"/> is in the store's time zone. <see cref="IsReprint"/>:
/// asked as a reprint, or printed before. <see cref="LogoUrl"/> is a root-relative media URL (<c>/user-content/…</c>, served
/// by the POS host too); <see cref="QrUrl"/> is the receipt QR link of the settings with the order number filled in.
/// Restaurant bills: <see cref="ServiceCharge"/> (inside <see cref="Total"/>), the table or order label and the guests.
/// </summary>
public record PosReceipt(
    long OrderId,
    DateTimeOffset SoldOn,
    string Header,
    string Footer,
    string TaxCode,
    string StoreName,
    string StoreAddress,
    string StorePhone,
    string RegisterCode,
    string RegisterName,
    string CashierName,
    string CustomerName,
    string CustomerPhone,
    bool IsWalkIn,
    IList<PosReceiptLine> Lines,
    decimal SubTotal,
    decimal Discount,
    string DiscountNames,
    decimal TaxAmount,
    decimal Total,
    string PaymentMethod,
    string PaymentMethodName,
    string TransferReference,
    decimal? Tendered,
    decimal? Change,
    bool IsReprint,
    int PrintCount,
    string LogoUrl,
    string QrUrl,
    decimal ServiceCharge = 0,
    string TabLabel = null,
    int? Guests = null);

public interface IPosReceiptService
{
    /// <summary>
    /// The receipt of a paid order sold at this register, counting the print. Another register's order or an unknown id =
    /// <see cref="PosErrors.OrderNotFound"/>; an order not paid (transfer awaited, cancelled) = <see cref="PosErrors.OrderNotPaid"/>.
    /// </summary>
    Task<Result<PosReceipt>> Print(long registerId, long orderId, bool reprint);
}

public class PosReceiptService(IRepository<PosSale> saleRepository, IRepository<Payment> paymentRepository, IConfiguration configuration, IStorageService storageService) : IPosReceiptService
{
    private static readonly OrderStatus[] Paid = [OrderStatus.PaymentReceived, OrderStatus.Invoiced, OrderStatus.Shipping, OrderStatus.Shipped, OrderStatus.Complete, OrderStatus.Closed];

    private readonly IRepository<PosSale> _saleRepository = saleRepository;
    private readonly IRepository<Payment> _paymentRepository = paymentRepository;
    private readonly IConfiguration _configuration = configuration;
    private readonly IStorageService _storageService = storageService;

    public async Task<Result<PosReceipt>> Print(long registerId, long orderId, bool reprint)
    {
        var sale = await _saleRepository.Query()
            .AsNoTracking()
            .Where(x => x.OrderId == orderId && x.RegisterId == registerId)
            .Select(x => new
            {
                x.Id,
                x.Tendered,
                x.Change,
                x.PrintCount,
                x.Register.Code,
                RegisterName = x.Register.Name,
                WarehouseName = x.Register.Warehouse.Name,
                Address = x.Register.Warehouse.Address,
                District = x.Register.Warehouse.Address.District.Name,
                Province = x.Register.Warehouse.Address.StateOrProvince.Name,
                CashierName = x.Cashier.FullName,
                IsWalkIn = x.Order.Customer.NormalizedUserName == WalkInCustomer.NormalizedUserName,
                CustomerName = x.Order.Customer.FullName,
                CustomerPhone = x.Order.Customer.PhoneNumber,
                x.Order.OrderStatus,
                x.Order.CreatedOn,
                x.Order.SubTotal,
                x.Order.DiscountAmount,
                x.Order.CouponRuleName,
                x.Order.TaxAmount,
                x.Order.OrderTotal,
                x.Order.PaymentMethod,
                x.Order.ServiceChargeAmount,
                TabType = x.Tab == null ? (PosTabType?)null : x.Tab.Type,
                x.TabId,
                TableName = x.Tab == null || x.Tab.Table == null ? null : x.Tab.Table.Name,
                Guests = x.Tab == null ? (int?)null : x.Tab.Guests,
                Lines = x.Order.OrderItems
                    .OrderBy(i => i.Id)
                    .Select(i => new PosReceiptLine(i.ProductId, i.Product.Name, i.Product.Sku, i.Quantity, i.ProductPrice, i.DiscountAmount, i.ProductPrice * i.Quantity))
                    .ToList()
            })
            .FirstOrDefaultAsync();
        if (sale == null)
        {
            return Result.Fail<PosReceipt>(PosErrors.OrderNotFound);
        }

        if (!Paid.Contains(sale.OrderStatus))
        {
            return Result.Fail<PosReceipt>(PosErrors.OrderNotPaid);
        }

        // Counted in the database, so two prints at once are both counted.
        await _saleRepository.Query()
            .Where(x => x.Id == sale.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.PrintCount, x => x.PrintCount + 1));

        var reference = await _paymentRepository.Query()
            .Where(x => x.OrderId == orderId && x.Status == PaymentStatus.Succeeded)
            .OrderBy(x => x.Id)
            .Select(x => x.GatewayTransactionId)
            .FirstOrDefaultAsync();

        var settings = PosSettings.Read(_configuration);
        var address = string.Join(", ", new[] { sale.Address?.AddressLine1, sale.Address?.AddressLine2, sale.District, sale.Province }
            .Where(x => !string.IsNullOrWhiteSpace(x)));
        var isWalkIn = sale.IsWalkIn;

        return Result.Ok(new PosReceipt(
            orderId,
            sale.CreatedOn.ToStoreTime(),
            settings.ReceiptHeader,
            settings.ReceiptFooter,
            settings.ReceiptTaxCode,
            sale.WarehouseName,
            address,
            sale.Address?.Phone,
            sale.Code,
            sale.RegisterName,
            sale.CashierName,
            isWalkIn ? WalkInCustomer.FullName : sale.CustomerName,
            isWalkIn ? null : sale.CustomerPhone,
            isWalkIn,
            sale.Lines,
            sale.SubTotal,
            sale.DiscountAmount,
            sale.CouponRuleName,
            sale.TaxAmount,
            sale.OrderTotal,
            sale.PaymentMethod,
            PaymentMethodName(sale.PaymentMethod),
            reference,
            sale.Tendered,
            sale.Change,
            reprint || sale.PrintCount > 0,
            sale.PrintCount + 1,
            settings.ReceiptLogo == null ? null : _storageService.GetMediaUrl(settings.ReceiptLogo),
            settings.ReceiptQrUrl?.Replace(PosSettings.OrderIdToken, orderId.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            sale.ServiceChargeAmount,
            sale.TabType is PosTabType type ? PosTabService.Label(type, sale.TableName, sale.TabId.Value) : null,
            sale.Guests is > 0 ? sale.Guests : null));
    }

    public static string PaymentMethodName(string method) => method switch
    {
        PosPaymentMethods.Cash => "Tiền mặt",
        PosPaymentMethods.VietQr => "Chuyển khoản VietQR",
        _ => method
    };
}
