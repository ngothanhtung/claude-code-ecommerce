using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Module.Checkouts.Models;
using VibeCommerce.Module.Checkouts.Services;
using VibeCommerce.Module.Checkouts.ViewModels;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Services;
using VibeCommerce.Module.Payments.Models;
using VibeCommerce.Module.Pos.Data;
using VibeCommerce.Module.Pos.Models;

namespace VibeCommerce.Module.Pos.Services;

public record PosSaleLine(long ProductId, int Quantity);

/// <summary>What the cashier rings up. No customer = "Khách lẻ".</summary>
public record PosCartRequest(IList<PosSaleLine> Lines, long? CustomerId, string CouponCode);

/// <summary>Where and by whom: the paired register (its warehouse) and the signed-in cashier.</summary>
public record PosSaleContext(long RegisterId, long WarehouseId, long DeviceId, long CashierId);

/// <summary>
/// A line as the server prices it. <see cref="Sellable"/> = false: the product can no longer be sold at the counter.
/// <see cref="Short"/>: more than <see cref="Available"/> units at the register's warehouse.
/// </summary>
public record PosQuoteLine(long ProductId, string Name, string Sku, int Quantity, decimal UnitPrice, decimal? OldPrice, decimal LineTotal,
    int? Available, bool Sellable, bool Short);

/// <summary>
/// The server's totals for the cart, computed like an online checkout (sale prices, automatic discounts and the coupon,
/// tax at the warehouse address, no shipping). <see cref="CouponError"/>: the entered coupon was not applied (the totals
/// are without it). <see cref="CanPay"/> = every line sellable and in stock.
/// </summary>
public record PosQuote(
    IList<PosQuoteLine> Lines,
    long CustomerId,
    string CustomerName,
    bool IsWalkIn,
    decimal SubTotal,
    decimal Discount,
    string DiscountNames,
    string CouponCode,
    string CouponError,
    decimal TaxAmount,
    bool PricesIncludeTax,
    decimal Total,
    int? RewardPointsToEarn,
    bool CanPay);

/// <summary>Selling at the counter (spec <c>pos-sales</c> and <c>pos-payments</c>). Errors are <see cref="PosErrors"/> codes.</summary>
public interface IPosSaleService
{
    /// <summary>Prices the cart without keeping anything (the checkout it computes with is rolled back).</summary>
    Task<Result<PosQuote>> Quote(PosSaleContext context, PosCartRequest request);

    /// <summary>
    /// Sells the cart in one transaction: the order (channel POS, stock held at the register's warehouse), the sale row and
    /// the payment. Cash: paid in full and complete (stock taken out). Sending the same <c>ClientSaleId</c> again returns the
    /// first sale; reusing it for another cart fails with <see cref="PosErrors.SaleIdConflict"/>.
    /// </summary>
    Task<PosSellResult> Sell(PosSaleContext context, PosSellRequest request);

    /// <summary>Cash always; VietQR once the store's account is set (with that account).</summary>
    IList<PosPaymentMethodOption> GetPaymentMethods();

    /// <summary>
    /// "Đã nhận tiền" for a VietQR order of the register waiting for payment: one payment (with the bank's transaction
    /// reference), the order completes and the held stock leaves. Confirming again returns the paid order (no second payment).
    /// </summary>
    Task<Result<PosSaleResult>> ConfirmTransfer(PosSaleContext context, long orderId, string reference);

    /// <summary>
    /// Cancels a VietQR order of the register still waiting for payment (its held stock is released; a restaurant bill
    /// gives its items back to the tab).
    /// </summary>
    Task<Result<PosSaleResult>> CancelTransfer(PosSaleContext context, long orderId);

    /// <summary>
    /// A bill of a restaurant tab: <see cref="Sell"/> for the items of <paramref name="tab"/> (whose cart the caller built
    /// from them), plus the service charge and the tab's paid quantities, in the same transaction. Cash closes the tab once
    /// nothing is left to pay.
    /// </summary>
    Task<PosSellResult> SellTab(PosSaleContext context, PosSellRequest request, PosTabSale tab);

    /// <summary>The transfer to show for a VietQR order waiting for payment (null when VietQR is not set up).</summary>
    PosVietQr VietQrFor(long orderId, decimal total);
}

public partial class PosSaleService(
    IPosCatalogService catalog,
    ICheckoutService checkoutService,
    IRepositoryWithTypedId<Checkout, Guid> checkoutRepository,
    IRepository<Warehouse> warehouseRepository,
    IRepository<User> userRepository,
    IPosStore store,
    IConfiguration configuration,
    IPosShiftService shifts,
    IOrderService orderService,
    IRepository<Order> orderRepository,
    IRepository<PosSale> saleRepository,
    IRepository<Payment> paymentRepository,
    IDomainEventPublisher events,
    IRepository<PosTab> tabRepository,
    IRepository<PosTabLine> tabLineRepository,
    ILogger<PosSaleService> logger) : IPosSaleService
{
    public const int MaxLines = 200;
    public const int MaxQuantity = 10_000;

    private readonly IPosCatalogService _catalog = catalog;
    private readonly ICheckoutService _checkoutService = checkoutService;
    private readonly IRepositoryWithTypedId<Checkout, Guid> _checkoutRepository = checkoutRepository;
    private readonly IRepository<Warehouse> _warehouseRepository = warehouseRepository;
    private readonly IRepository<User> _userRepository = userRepository;
    private readonly IPosStore _store = store;
    private readonly IConfiguration _configuration = configuration;
    private readonly IPosShiftService _shifts = shifts;
    private readonly IOrderService _orderService = orderService;
    private readonly IRepository<Order> _orderRepository = orderRepository;
    private readonly IRepository<PosSale> _saleRepository = saleRepository;
    private readonly IRepository<Payment> _paymentRepository = paymentRepository;
    private readonly IDomainEventPublisher _events = events;
    private readonly IRepository<PosTab> _tabRepository = tabRepository;
    private readonly IRepository<PosTabLine> _tabLineRepository = tabLineRepository;
    private readonly ILogger<PosSaleService> _logger = logger;

    public async Task<Result<PosQuote>> Quote(PosSaleContext context, PosCartRequest request)
    {
        var cart = await PrepareCart(context, request);
        if (!cart.Success)
        {
            return Result.Fail<PosQuote>(cart.Error);
        }

        var sellable = cart.Value.Lines.Where(x => cart.Value.Items.ContainsKey(x.ProductId)).ToList();
        CheckoutVm priced = null;
        if (sellable.Count > 0)
        {
            await using var transaction = await _store.BeginTransaction();
            try
            {
                priced = (await PriceCheckout(context, cart.Value, sellable)).Priced;
            }
            finally
            {
                // Never committed: the quote leaves no checkout behind.
                _store.ForgetChanges();
            }
        }

        return Result.Ok(ToQuote(cart.Value, priced));
    }

    /// <summary>The cart checked: lines merged per product, the customer resolved, the products as the register sells them.</summary>
    private sealed record PreparedCart(
        IList<PosSaleLine> Lines,
        Dictionary<long, PosCatalogItem> Items,
        long CustomerId,
        string CustomerName,
        bool IsWalkIn,
        string CustomerPhone,
        string CouponCode);

    private async Task<Result<PreparedCart>> PrepareCart(PosSaleContext context, PosCartRequest request)
    {
        var raw = request?.Lines ?? [];
        if (raw.Count == 0)
        {
            return Result.Fail<PreparedCart>(PosErrors.CartEmpty);
        }

        if (raw.Count > MaxLines || raw.Any(x => x == null || x.Quantity <= 0 || x.Quantity > MaxQuantity))
        {
            return Result.Fail<PreparedCart>(PosErrors.QuantityInvalid);
        }

        var lines = raw.GroupBy(x => x.ProductId).Select(g => new PosSaleLine(g.Key, g.Sum(x => x.Quantity))).ToList();
        if (lines.Any(x => x.Quantity > MaxQuantity))
        {
            return Result.Fail<PreparedCart>(PosErrors.QuantityInvalid);
        }

        var customer = await ResolveCustomer(request.CustomerId);
        if (customer == null)
        {
            return Result.Fail<PreparedCart>(PosErrors.CustomerNotFound);
        }

        var items = (await _catalog.GetItems(lines.Select(x => x.ProductId), context.WarehouseId)).ToDictionary(x => x.Id);
        var coupon = string.IsNullOrWhiteSpace(request.CouponCode) ? null : request.CouponCode.Trim();
        return Result.Ok(new PreparedCart(lines, items, customer.Value.Id, customer.Value.Name, customer.Value.IsWalkIn, customer.Value.Phone, coupon));
    }

    private async Task<(long Id, string Name, bool IsWalkIn, string Phone)?> ResolveCustomer(long? customerId)
    {
        var walkInId = PosSettings.Read(_configuration).WalkInCustomerId;
        if (walkInId == 0)
        {
            walkInId = await _userRepository.Query()
                .Where(x => x.NormalizedUserName == WalkInCustomer.NormalizedUserName)
                .Select(x => x.Id)
                .FirstOrDefaultAsync();
        }

        if (customerId == null || customerId == walkInId)
        {
            return walkInId == 0 ? null : (walkInId, WalkInCustomer.FullName, true, null);
        }

        var customer = await _userRepository.Query()
            .Where(x => x.Id == customerId && x.AccountType == AccountType.Customer && x.IsActive && !x.IsDeleted
                && !x.Roles.Any(r => r.RoleId == PosSeed.GuestRoleId))
            .Select(x => new { x.Id, x.FullName, x.PhoneNumber })
            .FirstOrDefaultAsync();
        return customer == null ? null : (customer.Id, customer.FullName, false, customer.PhoneNumber);
    }

    /// <summary>
    /// Creates the checkout of the sellable lines with the warehouse address for tax and no shipping, and prices it with the
    /// online checkout rules. The caller owns the transaction (a quote rolls it back, a sale keeps it).
    /// </summary>
    private async Task<(Checkout Checkout, CheckoutVm Priced, Address Address)> PriceCheckout(PosSaleContext context, PreparedCart cart, IList<PosSaleLine> lines)
    {
        var address = await _warehouseRepository.Query()
            .Where(x => x.Id == context.WarehouseId)
            .Select(x => x.Address)
            .FirstAsync();

        var checkout = await _checkoutService.Create(cart.CustomerId, context.CashierId,
            [.. lines.Select(x => new CartItemToCheckoutVm { ProductId = x.ProductId, Quantity = x.Quantity })], cart.CouponCode);
        checkout.TaxAmount = await _checkoutService.GetTax(checkout.Id, address.CountryId, address.StateOrProvinceId, address.ZipCode);
        checkout.ShippingAmount = 0;
        checkout.ShippingMethod = OrderCreateOptions.InStoreShippingMethod;
        await _checkoutRepository.SaveChangesAsync();

        return (checkout, await _checkoutService.GetCheckoutDetails(checkout.Id), address);
    }

    private static PosQuote ToQuote(PreparedCart cart, CheckoutVm priced)
    {
        Dictionary<long, CheckoutItemVm> pricedItems = priced?.Items.ToDictionary(x => x.ProductId) ?? [];
        var lines = cart.Lines.Select(line =>
        {
            var item = cart.Items.GetValueOrDefault(line.ProductId);
            var vm = pricedItems.GetValueOrDefault(line.ProductId);
            var unitPrice = vm?.CalculatedProductPrice.Price ?? item?.CurrentPrice ?? 0;
            return new PosQuoteLine(
                line.ProductId,
                vm?.ProductName ?? item?.Name,
                item?.Sku,
                line.Quantity,
                unitPrice,
                vm?.CalculatedProductPrice.OldPrice,
                unitPrice * line.Quantity,
                item?.Available,
                item != null,
                item?.Available is int available && line.Quantity > available);
        }).ToList();

        return new PosQuote(
            lines,
            cart.CustomerId,
            cart.CustomerName,
            cart.IsWalkIn,
            priced?.SubTotal ?? 0,
            priced?.Discount ?? 0,
            priced?.DiscountNames,
            cart.CouponCode,
            priced?.CouponValidationErrorMessage,
            priced?.TaxAmount ?? 0,
            priced?.IsProductPriceIncludeTax ?? false,
            priced?.OrderTotal ?? 0,
            priced?.RewardPointsToEarn,
            lines.Count > 0 && lines.All(x => x.Sellable && !x.Short));
    }
}
