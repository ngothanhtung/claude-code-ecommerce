using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Shipments.Models;

namespace VibeCommerce.Module.Shipments.Services;

public interface IShippingCarrierRegistry
{
    IReadOnlyList<IShippingCarrier> All { get; }

    /// <summary>The carrier with this id (case-insensitive), null when no module provides it.</summary>
    IShippingCarrier Find(string id);
}

public class ShippingCarrierRegistry(IEnumerable<IShippingCarrier> carriers) : IShippingCarrierRegistry
{
    public IReadOnlyList<IShippingCarrier> All { get; } = [.. carriers.GroupBy(x => x.Id, StringComparer.OrdinalIgnoreCase).Select(g => g.First())];

    public IShippingCarrier Find(string id) =>
        string.IsNullOrWhiteSpace(id) ? null : All.FirstOrDefault(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));
}

/// <summary>
/// Shipments without an integration: delivered by staff, a driver booked by hand (Grab / Be / Ahamove app) or a
/// carrier the shop books on its website. Staff type the tracking code / link and set the status.
/// </summary>
public class ManualCarrier : IShippingCarrier
{
    private const string NotSupported = "Vận đơn tự nhập không kết nối với đơn vị vận chuyển.";

    public string Id => ShippingCarriers.Manual;

    public string Name => "Tự giao / nhập tay";

    public CarrierFeatures Features => CarrierFeatures.None;

    public Task<bool> IsAvailable() => Task.FromResult(true);

    public Task<Result<IList<CarrierQuote>>> Quote(CarrierRequest request) => Task.FromResult(Result.Ok<IList<CarrierQuote>>([]));

    public Task<Result<CarrierBooking>> Book(CarrierRequest request) => Task.FromResult(Result.Fail<CarrierBooking>(NotSupported));

    public Task<Result> Cancel(Shipment shipment, string reason) => Task.FromResult(Result.Ok());

    public Task<Result<CarrierUpdate>> Track(Shipment shipment) => Task.FromResult(Result.Fail<CarrierUpdate>(NotSupported));

    public Task<Result<string>> GetLabelUrl(Shipment shipment) => Task.FromResult(Result.Fail<string>(NotSupported));

    public Task<Result<CarrierUpdate>> ParseWebhook(CarrierWebhook webhook) => Task.FromResult(Result.Fail<CarrierUpdate>(ResultErrors.NotFound));
}
