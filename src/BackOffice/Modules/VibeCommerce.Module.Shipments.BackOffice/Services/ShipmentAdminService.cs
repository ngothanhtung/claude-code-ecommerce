using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Shipments.BackOffice.ViewModels;
using VibeCommerce.Module.Shipments.Models;
using VibeCommerce.Module.Shipments.Services;

namespace VibeCommerce.Module.Shipments.BackOffice.Services;

/// <summary>Shipments of the back office; vendors only see and create their own.</summary>
public interface IShipmentAdminService
{
    /// <summary>A shipment form pre-filled with what is left to ship from a warehouse.</summary>
    Task<Result<ShipmentForm>> GetItemsToShip(long orderId, long warehouseId);

    Task<Result<IList<ShipmentListItem>>> GetByOrder(long orderId);

    Task<SmartTableResult<ShipmentListItem>> GetGrid(SmartTableParam param);

    Task<Result<ShipmentDetail>> Get(long id);

    /// <summary>Creates the shipment (lines with a quantity to ship) and returns its id.</summary>
    Task<Result<long>> Create(ShipmentForm model);
}

public class ShipmentAdminService(
    IRepository<Shipment> shipmentRepository,
    IShipmentService shipmentService,
    IRepository<Order> orderRepository,
    IBackOfficeContext backOffice) : IShipmentAdminService
{
    private readonly IRepository<Shipment> _shipmentRepository = shipmentRepository;
    private readonly IShipmentService _shipmentService = shipmentService;
    private readonly IRepository<Order> _orderRepository = orderRepository;
    private readonly IBackOfficeContext _backOffice = backOffice;

    public async Task<Result<ShipmentForm>> GetItemsToShip(long orderId, long warehouseId)
    {
        var access = await CheckOrder(orderId);
        if (!access.Success)
        {
            return Result.Fail<ShipmentForm>(access.Error);
        }

        var items = await _shipmentService.GetItemToShip(orderId, warehouseId);
        foreach (var item in items)
        {
            item.QuantityToShip = Math.Max(0, Math.Min(item.OrderedQuantity - item.ShippedQuantity, item.AvailableQuantity));
        }

        return Result.Ok(new ShipmentForm { OrderId = orderId, WarehouseId = warehouseId, Items = items });
    }

    public async Task<Result<IList<ShipmentListItem>>> GetByOrder(long orderId)
    {
        var access = await CheckOrder(orderId);
        if (!access.Success)
        {
            return Result.Fail<IList<ShipmentListItem>>(access.Error);
        }

        IList<ShipmentListItem> shipments = await _shipmentRepository.Query()
            .Where(x => x.OrderId == orderId)
            .Select(x => new ShipmentListItem(x.Id, x.TrackingNumber, x.OrderId, x.Warehouse.Name, x.CreatedOn))
            .ToListAsync();
        return Result.Ok(shipments);
    }

    public async Task<SmartTableResult<ShipmentListItem>> GetGrid(SmartTableParam param)
    {
        var query = _shipmentRepository.Query();
        if (!_backOffice.IsStoreWide)
        {
            var vendorId = await _backOffice.GetVendorScope();
            query = query.Where(x => x.VendorId == vendorId);
        }

        var search = param.ReadFilter<ShipmentGridSearch>();
        if (!string.IsNullOrWhiteSpace(search.TrackingNumber))
        {
            query = query.WhereContainsText(x => x.TrackingNumber, search.TrackingNumber);
        }

        if (search.OrderId is { } orderId)
        {
            query = query.Where(x => x.OrderId == orderId);
        }

        if (search.CreatedOn?.Before is { } before)
        {
            query = query.Where(x => x.CreatedOn <= before);
        }

        if (search.CreatedOn?.After is { } after)
        {
            query = query.Where(x => x.CreatedOn >= after);
        }

        return query.ToSmartTableResult(param, x => new ShipmentListItem(x.Id, x.TrackingNumber, x.OrderId, x.Warehouse.Name, x.CreatedOn));
    }

    public async Task<Result<ShipmentDetail>> Get(long id)
    {
        var shipment = await _shipmentRepository.Query()
            .Where(x => x.Id == id)
            .Select(x => new ShipmentDetail
            {
                Id = x.Id,
                OrderId = x.OrderId,
                VendorId = x.VendorId,
                WarehouseName = x.Warehouse.Name,
                TrackingNumber = x.TrackingNumber,
                CreatedOn = x.CreatedOn,
                ShippingAddress = new ShipmentAddress
                {
                    AddressLine1 = x.Order.ShippingAddress.AddressLine1,
                    AddressLine2 = x.Order.ShippingAddress.AddressLine2,
                    ContactName = x.Order.ShippingAddress.ContactName,
                    DistrictName = x.Order.ShippingAddress.District.Name,
                    StateOrProvinceName = x.Order.ShippingAddress.StateOrProvince.Name,
                    Phone = x.Order.ShippingAddress.Phone
                },
                Items = x.Items.Select(i => new ShipmentDetailItem
                {
                    Id = i.Id,
                    ProductId = i.Product.Id,
                    ProductName = i.Product.Name,
                    ProductSku = i.Product.Sku,
                    Quantity = i.Quantity
                }).ToList()
            })
            .FirstOrDefaultAsync();

        if (shipment == null)
        {
            return Result.Fail<ShipmentDetail>(ResultErrors.NotFound);
        }

        return await _backOffice.CanManage(shipment.VendorId)
            ? Result.Ok(shipment)
            : Result.Fail<ShipmentDetail>(BackOfficeContext.NoPermission);
    }

    public async Task<Result<long>> Create(ShipmentForm model)
    {
        var currentUser = await _backOffice.GetUser();
        var shipment = new Shipment
        {
            OrderId = model.OrderId,
            WarehouseId = model.WarehouseId,
            CreatedById = currentUser.Id,
            TrackingNumber = model.TrackingNumber,
            CreatedOn = DateTimeOffset.UtcNow,
            LatestUpdatedOn = DateTimeOffset.UtcNow,
            VendorId = _backOffice.IsStoreWide ? null : currentUser.VendorId
        };

        foreach (var item in model.Items.Where(x => x.QuantityToShip > 0))
        {
            shipment.Items.Add(new ShipmentItem
            {
                Shipment = shipment,
                Quantity = item.QuantityToShip,
                ProductId = item.ProductId,
                OrderItemId = item.OrderItemId
            });
        }

        var result = await _shipmentService.CreateShipment(shipment);
        return result.Success ? Result.Ok(shipment.Id) : Result.Fail<long>(result.Error);
    }

    private async Task<Result> CheckOrder(long orderId)
    {
        var order = await _orderRepository.Query().FirstOrDefaultAsync(x => x.Id == orderId);
        if (order == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        return await _backOffice.CanManage(order.VendorId) ? Result.Ok() : Result.Fail(BackOfficeContext.NoPermission);
    }
}
