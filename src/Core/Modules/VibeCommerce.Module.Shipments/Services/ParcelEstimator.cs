using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Inventory.Models;

namespace VibeCommerce.Module.Shipments.Services;

/// <summary>Parcel size from the products' weights and the default box (settings <c>Shipments.Default*</c>).</summary>
public interface IParcelEstimator
{
    Task<CarrierParcel> Estimate(IEnumerable<(long ProductId, int Quantity)> lines);

    /// <summary>The warehouse goods of a seller leave from by default (first active one by priority).</summary>
    Task<long?> DefaultWarehouseId(long? vendorId = null);
}

public class ParcelEstimator(IRepository<Product> productRepository, IRepository<Warehouse> warehouseRepository, IConfiguration configuration) : IParcelEstimator
{
    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IRepository<Warehouse> _warehouseRepository = warehouseRepository;
    private readonly IConfiguration _configuration = configuration;

    public async Task<CarrierParcel> Estimate(IEnumerable<(long ProductId, int Quantity)> lines)
    {
        var settings = ShipmentSettings.Read(_configuration);
        var list = lines.Where(x => x.Quantity > 0).ToList();
        var ids = list.Select(x => x.ProductId).Distinct().ToList();
        var weights = await _productRepository.Query().Where(x => ids.Contains(x.Id)).Select(x => new { x.Id, x.Weight }).ToDictionaryAsync(x => x.Id, x => x.Weight);
        var known = list.Sum(x => (weights.GetValueOrDefault(x.ProductId) ?? 0) * x.Quantity);
        var anyUnknown = list.Any(x => weights.GetValueOrDefault(x.ProductId) is null or <= 0);
        return new CarrierParcel
        {
            // Products without a weight: at least the default parcel weight.
            Weight = anyUnknown ? Math.Max(known, settings.DefaultWeight) : Math.Max(1, known),
            Length = settings.DefaultLength,
            Width = settings.DefaultWidth,
            Height = settings.DefaultHeight
        };
    }

    public async Task<long?> DefaultWarehouseId(long? vendorId = null) =>
        await _warehouseRepository.Query()
            .Where(x => x.IsActive && x.VendorId == vendorId)
            .OrderBy(x => x.Priority).ThenBy(x => x.Id)
            .Select(x => (long?)x.Id)
            .FirstOrDefaultAsync();
}
