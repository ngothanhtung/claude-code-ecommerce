using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Shipments.Models;
using VibeCommerce.Module.Shipments.Services;

namespace VibeCommerce.Module.ShippingGrab.Services;

/// <summary>
/// GrabExpress on-demand delivery (inner city): quotes, bookings, cancellation, the driver's position and the tracking
/// webhook. Grab needs exact coordinates for both ends: the warehouse's pinned point and the drop-off point of the shipment.
/// </summary>
public class GrabCarrier(IGrabClient client) : IShippingCarrier
{
    private readonly IGrabClient _client = client;

    public string Id => ShippingCarriers.Grab;

    public string Name => "GrabExpress";

    public CarrierFeatures Features =>
        CarrierFeatures.Quote | CarrierFeatures.Booking | CarrierFeatures.Cancel | CarrierFeatures.LiveLocation
        | CarrierFeatures.NeedsCoordinates | CarrierFeatures.Webhook;

    public async Task<bool> IsAvailable()
    {
        var provider = await _client.GetProvider();
        return provider is { IsEnabled: true } && GrabClient.Read(provider).IsConfigured;
    }

    public async Task<Result<IList<CarrierQuote>>> Quote(CarrierRequest request)
    {
        var check = CheckPoints(request);
        if (!check.Success)
        {
            return Result.Fail<IList<CarrierQuote>>(check.Error);
        }

        var settings = await _client.GetSettings();
        var quoted = await _client.Send(settings, HttpMethod.Post, "/v1/deliveries/quotes", new JsonObject
        {
            ["serviceType"] = settings.ServiceType,
            ["vehicleType"] = settings.VehicleType,
            ["packages"] = Packages(request),
            ["origin"] = Place(request.From),
            ["destination"] = Place(request.To)
        });
        if (!quoted.Success)
        {
            return Result.Fail<IList<CarrierQuote>>(quoted.Error);
        }

        IList<CarrierQuote> quotes = [.. (quoted.Value?["quotes"] as JsonArray ?? [])
            .OfType<JsonObject>()
            .Select(q => new CarrierQuote
            {
                ServiceCode = q["service"]?["type"]?.ToString() ?? settings.ServiceType,
                ServiceName = string.Join(" · ", new[] { q["service"]?["name"]?.ToString() ?? "GrabExpress", q["service"]?["type"]?.ToString() }.Where(x => !string.IsNullOrWhiteSpace(x))),
                Fee = Money(q["amount"], q["currency"]) ?? 0,
                ExpectedDeliveryOn = Date(q["estimatedTimeline"]?["dropoff"]),
                Distance = (int?)Number(q["distance"])
            })];
        return quotes.Count == 0 ? Result.Fail<IList<CarrierQuote>>("GrabExpress không báo được phí cho tuyến này.") : Result.Ok(quotes);
    }

    public async Task<Result<CarrierBooking>> Book(CarrierRequest request)
    {
        var check = CheckPoints(request);
        if (!check.Success)
        {
            return Result.Fail<CarrierBooking>(check.Error);
        }

        if (string.IsNullOrWhiteSpace(request.To.Phone))
        {
            return Result.Fail<CarrierBooking>("Địa chỉ nhận chưa có số điện thoại.");
        }

        var settings = await _client.GetSettings();
        var senderPhone = string.IsNullOrWhiteSpace(settings.SenderPhone) ? request.From.Phone : settings.SenderPhone;
        if (string.IsNullOrWhiteSpace(senderPhone) && string.IsNullOrWhiteSpace(settings.SenderEmail))
        {
            return Result.Fail<CarrierBooking>("Grab cần số điện thoại người gửi: nhập ở cấu hình GrabExpress hoặc địa chỉ kho.");
        }

        var body = new JsonObject
        {
            ["merchantOrderID"] = request.ClientCode,
            ["serviceType"] = string.IsNullOrWhiteSpace(request.ServiceCode) ? settings.ServiceType : request.ServiceCode,
            ["vehicleType"] = settings.VehicleType,
            ["paymentMethod"] = string.IsNullOrWhiteSpace(settings.PaymentMethod) ? "CASHLESS" : settings.PaymentMethod,
            ["packages"] = Packages(request),
            ["origin"] = Place(request.From),
            ["destination"] = Place(request.To),
            ["sender"] = Contact(string.IsNullOrWhiteSpace(settings.SenderName) ? request.From.Name : settings.SenderName, senderPhone, settings.SenderEmail, request.Note),
            ["recipient"] = Contact(request.To.Name, request.To.Phone, request.To.Email, null)
        };
        if (request.CodAmount > 0)
        {
            body["codType"] = "REGULAR";
            body["cashOnDelivery"] = new JsonObject { ["amount"] = (long)Math.Round(request.CodAmount) };
        }

        var created = await _client.Send(settings, HttpMethod.Post, "/v1/deliveries", body);
        if (!created.Success)
        {
            return Result.Fail<CarrierBooking>(created.Error);
        }

        var id = created.Value?["deliveryID"]?.ToString();
        if (string.IsNullOrWhiteSpace(id))
        {
            return Result.Fail<CarrierBooking>("GrabExpress không trả về mã giao hàng.");
        }

        var status = created.Value?["status"]?.ToString() ?? "ALLOCATING";
        return Result.Ok(new CarrierBooking
        {
            TrackingNumber = id,
            ServiceName = "GrabExpress " + (body["serviceType"]?.ToString() ?? "").ToLowerInvariant(),
            Fee = Money(created.Value?["quote"]?["amount"], created.Value?["quote"]?["currency"]),
            ExpectedDeliveryOn = Date(created.Value?["quote"]?["estimatedTimeline"]?["dropoff"]),
            TrackingUrl = Blank(created.Value?["trackingURL"]?.ToString()),
            CarrierStatus = status,
            Status = GrabStatuses.Map(status) ?? ShipmentStatus.Pending
        });
    }

    public async Task<Result> Cancel(Shipment shipment, string reason)
    {
        var settings = await _client.GetSettings();
        var cancelled = await _client.Send(settings, HttpMethod.Delete, "/v1/deliveries/" + Uri.EscapeDataString(shipment.TrackingNumber));
        return cancelled.Success ? Result.Ok() : Result.Fail(cancelled.Error.Replace("GrabExpress:", "GrabExpress không cho huỷ:"));
    }

    public async Task<Result<CarrierUpdate>> Track(Shipment shipment)
    {
        var settings = await _client.GetSettings();
        var detail = await _client.Send(settings, HttpMethod.Get, "/v1/deliveries/" + Uri.EscapeDataString(shipment.TrackingNumber));
        if (!detail.Success)
        {
            return Result.Fail<CarrierUpdate>(detail.Error);
        }

        var data = detail.Value;
        var status = data?["status"]?.ToString();
        var courier = data?["courier"] as JsonObject;
        var timeline = data?["timeline"] as JsonObject;
        var update = new CarrierUpdate
        {
            TrackingNumber = data?["deliveryID"]?.ToString() ?? shipment.TrackingNumber,
            CarrierStatus = status,
            Status = GrabStatuses.Map(status),
            Description = GrabStatuses.Describe(status),
            Reason = Blank(data?["advanceInfo"]?["failedReason"]?.ToString()),
            TrackingUrl = Blank(data?["trackingURL"]?.ToString()),
            Fee = Money(data?["quote"]?["amount"], data?["quote"]?["currency"]),
            ExpectedDeliveryOn = Date(data?["quote"]?["estimatedTimeline"]?["dropoff"]),
            Courier = courier == null ? null : new CourierInfo
            {
                Name = Blank(courier["name"]?.ToString()),
                Phone = CarrierPhone.ToLocal(Blank(courier["phone"]?.ToString())),
                PhotoUrl = Blank(courier["pictureURL"]?.ToString()),
                Vehicle = string.Join(" · ", new[] { courier["vehicle"]?["licensePlate"]?.ToString(), courier["vehicle"]?["model"]?.ToString() }.Where(x => !string.IsNullOrWhiteSpace(x))),
                Location = Point(Number(courier["coordinates"]?["latitude"]), Number(courier["coordinates"]?["longitude"]))
            }
        };

        // The timeline gives the time of each step reached so far.
        if (timeline != null)
        {
            void Step(string key, string carrierStatus, ShipmentStatus mapped, string text)
            {
                if (Date(timeline[key]) is { } at)
                {
                    update.History.Add(new CarrierHistoryEntry(carrierStatus, mapped, at, text, null));
                }
            }

            Step("pickup", "PICKING_UP", ShipmentStatus.PickingUp, GrabStatuses.Describe("PICKING_UP"));
            Step("dropoff", "PENDING_DROP_OFF", ShipmentStatus.InTransit, GrabStatuses.Describe("PENDING_DROP_OFF"));
            Step("completed", "COMPLETED", ShipmentStatus.Delivered, GrabStatuses.Describe("COMPLETED"));
            Step("return", "RETURNED", ShipmentStatus.Returned, GrabStatuses.Describe("RETURNED"));
            Step("cancel", "CANCELED", ShipmentStatus.Cancelled, GrabStatuses.Describe("CANCELED"));
            Step("fail", "FAILED", ShipmentStatus.Cancelled, GrabStatuses.Describe("FAILED"));
            // The current status is the newest step: its time is the newest timeline entry.
            update.OccurredOn = update.History.Where(x => x.Status == update.Status).Select(x => (DateTimeOffset?)x.OccurredOn).Max();
        }

        return Result.Ok(update);
    }

    public Task<Result<string>> GetLabelUrl(Shipment shipment) =>
        Task.FromResult(Result.Fail<string>("GrabExpress không có nhãn in: tài xế lấy hàng trực tiếp."));

    public async Task<Result<CarrierUpdate>> ParseWebhook(CarrierWebhook webhook)
    {
        var settings = await _client.GetSettings();
        var given = webhook.Header("Authorization") ?? webhook.QueryValue("token");
        if (given != null && given.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            given = given[7..];
        }

        if (!SameSecret(settings.WebhookSecret, given))
        {
            return Result.Fail<CarrierUpdate>(ResultErrors.Forbidden);
        }

        JsonNode json;
        try
        {
            json = JsonNode.Parse(webhook.Body ?? "");
        }
        catch (JsonException)
        {
            return Result.Fail<CarrierUpdate>("Nội dung webhook không hợp lệ.");
        }

        var status = json?["status"]?.ToString();
        var driver = json?["driver"] as JsonObject;
        var timestamp = Number(json?["timestamp"]);
        return Result.Ok(new CarrierUpdate
        {
            TrackingNumber = json?["deliveryID"]?.ToString(),
            CarrierStatus = status,
            Status = GrabStatuses.Map(status),
            OccurredOn = timestamp is > 0 ? DateTimeOffset.FromUnixTimeSeconds((long)timestamp.Value) : null,
            Description = GrabStatuses.Describe(status),
            Reason = Blank(json?["failedReason"]?.ToString()),
            TrackingUrl = Blank(json?["trackURL"]?.ToString()),
            Courier = driver == null ? null : new CourierInfo
            {
                Name = Blank(driver["name"]?.ToString()),
                Phone = CarrierPhone.ToLocal(Blank(driver["phone"]?.ToString())),
                Vehicle = Blank(driver["licensePlate"]?.ToString()),
                PhotoUrl = Blank(driver["photoURL"]?.ToString()),
                Location = Point(Number(driver["currentLat"]), Number(driver["currentLng"]))
            }
        });
    }

    private static Result CheckPoints(CarrierRequest request)
    {
        if (request.From.Point == null)
        {
            return Result.Fail("Grab cần vị trí kho gửi: ghim vị trí kho trên bản đồ (Kho > Danh sách kho).");
        }

        return request.To.Point == null ? Result.Fail("Grab cần vị trí điểm giao: ghim điểm giao trên bản đồ.") : Result.Ok();
    }

    private static JsonObject Place(CarrierAddress address) => new()
    {
        ["address"] = address.FullAddress,
        // Keywords = what the driver looks for (house number and street); the people go in sender / recipient.
        ["keywords"] = string.IsNullOrWhiteSpace(address.Street) ? address.FullAddress : address.Street.Trim(),
        ["coordinates"] = new JsonObject
        {
            ["latitude"] = Math.Round(address.Point!.Value.Latitude, 7),
            ["longitude"] = Math.Round(address.Point!.Value.Longitude, 7)
        }
    };

    private static JsonObject Contact(string name, string phone, string email, string instruction)
    {
        var contact = new JsonObject
        {
            ["firstName"] = string.IsNullOrWhiteSpace(name) ? "Khách hàng" : name.Trim(),
            ["phone"] = CarrierPhone.ToE164(phone),
            ["smsEnabled"] = true
        };
        if (!string.IsNullOrWhiteSpace(email))
        {
            contact["email"] = email.Trim();
        }

        if (!string.IsNullOrWhiteSpace(instruction))
        {
            contact["instruction"] = instruction.Length > 1000 ? instruction[..1000] : instruction;
        }

        return contact;
    }

    private static JsonArray Packages(CarrierRequest request)
    {
        var items = request.Items.Where(x => x.Quantity > 0).ToList();
        var packages = new JsonArray();
        if (items.Count == 0)
        {
            items = [new CarrierItem { Name = "Hàng hoá", Quantity = 1 }];
        }

        var share = Math.Max(1, request.Parcel.Weight / items.Count);
        foreach (var item in items)
        {
            packages.Add(new JsonObject
            {
                ["name"] = Cut(item.Name, 500),
                ["description"] = Cut(string.IsNullOrWhiteSpace(item.Code) ? item.Name : $"{item.Name} ({item.Code})", 500),
                ["quantity"] = item.Quantity,
                ["price"] = (long)Math.Round(item.Price),
                ["dimensions"] = new JsonObject
                {
                    ["height"] = Math.Max(1, request.Parcel.Height),
                    ["width"] = Math.Max(1, request.Parcel.Width),
                    ["depth"] = Math.Max(1, request.Parcel.Length),
                    ["weight"] = item.Weight is > 0 ? item.Weight.Value * item.Quantity : share
                }
            });
        }

        return packages;
    }

    private static bool SameSecret(string expected, string given) =>
        !string.IsNullOrWhiteSpace(expected) && given != null
        && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected.Trim()), Encoding.UTF8.GetBytes(given.Trim()));

    private static GeoPoint? Point(double? latitude, double? longitude) => GeoPoint.Of(latitude, longitude);

    /// <summary>Amounts are in the major unit (VND has exponent 0).</summary>
    private static decimal? Money(JsonNode amount, JsonNode currency) => Number(amount) is { } value ? (decimal)value : null;

    private static double? Number(JsonNode node) => node?.GetValueKind() switch
    {
        JsonValueKind.Number => node.GetValue<double>(),
        JsonValueKind.String when double.TryParse(node.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) => value,
        _ => null
    };

    private static DateTimeOffset? Date(JsonNode node) =>
        node?.GetValueKind() == JsonValueKind.String && DateTimeOffset.TryParse(node.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var value)
            ? value.ToUniversalTime()
            : null;

    private static string Blank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string Cut(string value, int max) => value == null || value.Length <= max ? value : value[..max];
}
