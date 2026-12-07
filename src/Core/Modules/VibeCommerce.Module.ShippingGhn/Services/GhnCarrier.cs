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

namespace VibeCommerce.Module.ShippingGhn.Services;

/// <summary>
/// Giao Hàng Nhanh: prices, bookings, cancellation, A5 labels, tracking and the order-status webhook. Addresses use
/// GHN's new 2-level units (province + ward names, <c>is_new_to_address</c>), like the store's own location data.
/// </summary>
public class GhnCarrier(IGhnClient client) : IShippingCarrier
{
    /// <summary>GHN's limits: COD up to 50,000,000 VND, declared value up to 5,000,000 VND, 50 kg, 200 cm.</summary>
    public const decimal MaxCod = 50_000_000;
    public const decimal MaxInsurance = 5_000_000;
    public const int HeavyWeight = 20_000;

    private readonly IGhnClient _client = client;

    public string Id => ShippingCarriers.Ghn;

    public string Name => "Giao Hàng Nhanh";

    public CarrierFeatures Features =>
        CarrierFeatures.Quote | CarrierFeatures.Booking | CarrierFeatures.Cancel | CarrierFeatures.Label | CarrierFeatures.Webhook;

    public async Task<bool> IsAvailable()
    {
        var provider = await _client.GetProvider();
        return provider is { IsEnabled: true } && GhnClient.Read(provider).IsConfigured;
    }

    public async Task<Result<IList<CarrierQuote>>> Quote(CarrierRequest request)
    {
        var settings = await _client.GetSettings();
        var route = await Route(settings, request);
        if (!route.Success)
        {
            return Result.Fail<IList<CarrierQuote>>(route.Error);
        }

        var (from, to) = route.Value;
        var services = await _client.Send(settings, HttpMethod.Post, "/v2/shipping-order/available-services", new JsonObject
        {
            ["shop_id"] = settings.ShopId,
            ["is_new_from_address"] = true,
            ["from_ward_id_v2"] = from.Ward.Id,
            ["from_address_v2"] = from.FullAddress,
            ["is_new_to_address"] = true,
            ["to_ward_id_v2"] = to.Ward.Id,
            ["to_address_v2"] = to.FullAddress
        });
        if (!services.Success)
        {
            return Result.Fail<IList<CarrierQuote>>(services.Error);
        }

        var types = (services.Value as JsonArray ?? [])
            .OfType<JsonObject>()
            .Select(x => (Type: Int(x["service_type_id"]), Name: x["short_name"]?.ToString()))
            .Where(x => x.Type is 2 or 5)
            .GroupBy(x => x.Type)
            .Select(g => g.First())
            .ToList();
        if (types.Count == 0)
        {
            return Result.Fail<IList<CarrierQuote>>("GHN không có dịch vụ cho tuyến này.");
        }

        var quotes = new List<CarrierQuote>();
        string lastError = null;
        foreach (var (type, name) in types)
        {
            var fee = await Fee(settings, request, from, to, type);
            if (!fee.Success)
            {
                lastError = fee.Error;
                continue;
            }

            quotes.Add(new CarrierQuote
            {
                ServiceCode = type.ToString(CultureInfo.InvariantCulture),
                ServiceName = string.IsNullOrWhiteSpace(name) ? type == 5 ? "Hàng nặng" : "Hàng nhẹ" : name,
                Fee = fee.Value
            });
        }

        // GHN prices light parcels (< 20 kg) with service 2 and heavy ones with service 5: the matching one first.
        var preferred = request.Parcel.Weight >= HeavyWeight ? "5" : "2";
        return quotes.Count == 0
            ? Result.Fail<IList<CarrierQuote>>(lastError ?? "GHN không báo được phí.")
            : Result.Ok<IList<CarrierQuote>>([.. quotes.OrderBy(x => x.ServiceCode == preferred ? 0 : 1)]);
    }

    /// <summary>The fee of one service type for the parcel (checkout prices use it too).</summary>
    public async Task<Result<decimal>> Fee(GhnSettings settings, CarrierRequest request, GhnLocation from, GhnLocation to, int serviceType)
    {
        var body = new JsonObject
        {
            ["service_type_id"] = serviceType,
            ["is_new_from_address"] = true,
            ["from_ward_id_v2"] = from.Ward.Id,
            ["from_address_v2"] = from.FullAddress,
            ["is_new_to_address"] = true,
            ["to_ward_id_v2"] = to.Ward.Id,
            ["to_address_v2"] = to.FullAddress,
            ["weight"] = Math.Max(1, request.Parcel.Weight),
            ["length"] = Math.Max(1, request.Parcel.Length),
            ["width"] = Math.Max(1, request.Parcel.Width),
            ["height"] = Math.Max(1, request.Parcel.Height),
            ["insurance_value"] = Insurance(settings, request),
            ["cod_value"] = (long)Math.Round(request.CodAmount)
        };
        if (serviceType == 5)
        {
            body["items"] = Items(request);
        }

        var fee = await _client.Send(settings, HttpMethod.Post, "/v2/shipping-order/fee", body);
        return fee.Success ? Result.Ok((decimal)(Long(fee.Value?["total"]) ?? 0)) : Result.Fail<decimal>(fee.Error);
    }

    public async Task<Result<(GhnLocation From, GhnLocation To)>> Route(GhnSettings settings, CarrierRequest request)
    {
        var from = await _client.Locate(settings, request.From);
        if (!from.Success)
        {
            return Result.Fail<(GhnLocation, GhnLocation)>("Kho gửi: " + from.Error);
        }

        var to = await _client.Locate(settings, request.To);
        return to.Success ? Result.Ok((from.Value, to.Value)) : Result.Fail<(GhnLocation, GhnLocation)>("Địa chỉ nhận: " + to.Error);
    }

    public async Task<Result<CarrierBooking>> Book(CarrierRequest request)
    {
        var settings = await _client.GetSettings();
        if (request.CodAmount > MaxCod)
        {
            return Result.Fail<CarrierBooking>($"GHN chỉ thu hộ tối đa {MaxCod:N0} đ.");
        }

        if (string.IsNullOrWhiteSpace(request.To.Phone))
        {
            return Result.Fail<CarrierBooking>("Địa chỉ nhận chưa có số điện thoại.");
        }

        var route = await Route(settings, request);
        if (!route.Success)
        {
            return Result.Fail<CarrierBooking>(route.Error);
        }

        var (from, to) = route.Value;
        var serviceType = int.TryParse(request.ServiceCode, out var chosen) && chosen is 2 or 5
            ? chosen
            : request.Parcel.Weight >= HeavyWeight ? 5 : 2;
        var content = string.Join(", ", request.Items.Select(x => $"{x.Name} x{x.Quantity}"));
        var body = new JsonObject
        {
            ["client_order_code"] = request.ClientCode,
            ["payment_type_id"] = settings.PaymentTypeId is 1 or 2 ? settings.PaymentTypeId : 1,
            ["required_note"] = string.IsNullOrWhiteSpace(settings.RequiredNote) ? "CHOXEMHANGKHONGTHU" : settings.RequiredNote,
            ["service_type_id"] = serviceType,
            ["note"] = Cut(request.Note, 5000),
            ["content"] = Cut(content, 2000),
            ["to_name"] = Cut(request.To.Name, 1024),
            ["to_phone"] = CarrierPhone.ToLocal(request.To.Phone),
            ["to_address"] = Cut(to.FullAddress, 1024),
            ["to_ward_name"] = to.Ward.Name,
            ["to_province_name"] = to.Province.Name,
            ["is_new_to_address"] = true,
            ["from_name"] = Cut(request.From.Name, 1024),
            ["from_phone"] = CarrierPhone.ToLocal(request.From.Phone),
            ["from_address"] = Cut(from.FullAddress, 1024),
            ["from_ward_name"] = from.Ward.Name,
            ["from_province_name"] = from.Province.Name,
            ["is_new_from_address"] = true,
            ["return_name"] = Cut(request.From.Name, 1024),
            ["return_phone"] = CarrierPhone.ToLocal(request.From.Phone),
            ["return_address"] = Cut(from.FullAddress, 1024),
            ["return_ward_name"] = from.Ward.Name,
            ["return_province_name"] = from.Province.Name,
            ["is_new_return_address"] = true,
            ["cod_amount"] = (long)Math.Round(request.CodAmount),
            ["insurance_value"] = Insurance(settings, request),
            ["weight"] = Math.Max(1, request.Parcel.Weight),
            ["length"] = Math.Max(1, request.Parcel.Length),
            ["width"] = Math.Max(1, request.Parcel.Width),
            ["height"] = Math.Max(1, request.Parcel.Height),
            ["items"] = Items(request)
        };
        if (string.IsNullOrWhiteSpace(request.From.Phone))
        {
            // Without a warehouse phone GHN uses the shop profile.
            body.Remove("from_phone");
            body.Remove("return_phone");
        }

        var created = await _client.Send(settings, HttpMethod.Post, "/v2/shipping-order/create", body);
        if (!created.Success)
        {
            return Result.Fail<CarrierBooking>(created.Error);
        }

        var code = created.Value?["order_code"]?.ToString();
        if (string.IsNullOrWhiteSpace(code))
        {
            return Result.Fail<CarrierBooking>("GHN không trả về mã vận đơn.");
        }

        return Result.Ok(new CarrierBooking
        {
            TrackingNumber = code,
            ServiceName = "GHN " + (serviceType == 5 ? "hàng nặng" : "hàng nhẹ"),
            Fee = Long(created.Value?["total_fee"]),
            ExpectedDeliveryOn = Date(created.Value?["expected_delivery_time"]),
            TrackingUrl = GhnSettings.TrackingPage(code),
            CarrierStatus = "ready_to_pick",
            Status = ShipmentStatus.Pending
        });
    }

    public async Task<Result> Cancel(Shipment shipment, string reason)
    {
        var settings = await _client.GetSettings();
        var cancelled = await _client.Send(settings, HttpMethod.Post, "/v2/switch-status/cancel", new JsonObject
        {
            ["order_codes"] = new JsonArray(shipment.TrackingNumber),
            ["reason_code"] = "GHN-CANCEL-OTHER",
            ["reason"] = Cut(reason ?? "Shop huỷ đơn", 500)
        });
        if (!cancelled.Success)
        {
            return cancelled;
        }

        var entry = (cancelled.Value as JsonArray ?? []).OfType<JsonObject>().FirstOrDefault();
        return entry?["result"]?.GetValueKind() == JsonValueKind.False
            ? Result.Fail("GHN không cho huỷ: " + (entry["message"]?.ToString() ?? "đơn đã được lấy hàng."))
            : Result.Ok();
    }

    public async Task<Result<CarrierUpdate>> Track(Shipment shipment)
    {
        var settings = await _client.GetSettings();
        var detail = await _client.Send(settings, HttpMethod.Get, "/v2/shipping-order/detail?order_code=" + Uri.EscapeDataString(shipment.TrackingNumber));
        if (!detail.Success)
        {
            return Result.Fail<CarrierUpdate>(detail.Error);
        }

        var data = detail.Value;
        var status = data?["status"]?.ToString();
        var update = new CarrierUpdate
        {
            TrackingNumber = data?["order_code"]?.ToString() ?? shipment.TrackingNumber,
            CarrierStatus = status,
            Status = GhnStatuses.Map(status),
            OccurredOn = Date(data?["updated_date"]),
            Description = GhnStatuses.Describe(status),
            ExpectedDeliveryOn = Date(data?["leadtime"]),
            CodAmount = Long(data?["cod_amount"]),
            CodTransferredOn = Date(data?["cod_transfer_date"]),
            TrackingUrl = GhnSettings.TrackingPage(shipment.TrackingNumber)
        };

        // The order log (not in GHN's documented sample, but returned): earlier steps for the timeline.
        foreach (var log in (data?["log"] as JsonArray ?? []).OfType<JsonObject>())
        {
            var logStatus = log["status"]?.ToString();
            if (GhnStatuses.Map(logStatus) is { } mapped && Date(log["updated_date"]) is { } at)
            {
                update.History.Add(new CarrierHistoryEntry(logStatus, mapped, at, GhnStatuses.Describe(logStatus), null));
            }
        }

        return Result.Ok(update);
    }

    public async Task<Result<string>> GetLabelUrl(Shipment shipment)
    {
        var settings = await _client.GetSettings();
        var token = await _client.Send(settings, HttpMethod.Post, "/v2/a5/gen-token", new JsonObject { ["order_codes"] = new JsonArray(shipment.TrackingNumber) });
        if (!token.Success)
        {
            return Result.Fail<string>(token.Error);
        }

        var value = token.Value?["token"]?.ToString();
        return string.IsNullOrWhiteSpace(value) ? Result.Fail<string>("GHN không trả về mã in.") : Result.Ok(settings.PrintUrl(value));
    }

    public async Task<Result<CarrierUpdate>> ParseWebhook(CarrierWebhook webhook)
    {
        var settings = await _client.GetSettings();
        var given = webhook.QueryValue("token") ?? webhook.Header("X-Webhook-Token");
        if (!SameSecret(settings.WebhookToken, given))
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

        var type = json?["Type"]?.ToString()?.ToLowerInvariant();
        var status = json?["Status"]?.ToString();
        var statusChange = type is "create" or "switch_status";
        var fee = Long(json?["TotalFee"]);
        var update = new CarrierUpdate
        {
            TrackingNumber = json?["OrderCode"]?.ToString(),
            CarrierStatus = statusChange ? status : null,
            Status = statusChange ? GhnStatuses.Map(status) : null,
            OccurredOn = Date(json?["Time"]),
            Description = statusChange ? GhnStatuses.Describe(status) : null,
            Reason = Blank(json?["Reason"]?.ToString()),
            Location = Blank(json?["Warehouse"]?.ToString()),
            Fee = fee is > 0 ? fee : null,
            CodAmount = type is "update_cod" ? Long(json?["CODAmount"]) : null,
            CodTransferredOn = Date(json?["CODTransferDate"]),
            Courier = Blank(json?["ShipperName"]?.ToString()) is { } shipper
                ? new CourierInfo { Name = shipper, Phone = Blank(json?["ShipperPhone"]?.ToString()) }
                : null
        };
        return Result.Ok(update);
    }

    private static bool SameSecret(string expected, string given) =>
        !string.IsNullOrWhiteSpace(expected) && given != null
        && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected.Trim()), Encoding.UTF8.GetBytes(given.Trim()));

    private static long Insurance(GhnSettings settings, CarrierRequest request) =>
        settings.DeclareValue ? (long)Math.Round(Math.Min(MaxInsurance, Math.Max(0, request.GoodsValue))) : 0;

    private static JsonArray Items(CarrierRequest request)
    {
        var items = new JsonArray();
        foreach (var item in request.Items.Where(x => x.Quantity > 0))
        {
            var entry = new JsonObject
            {
                ["name"] = Cut(item.Name, 512),
                ["code"] = Cut(item.Code, 100),
                ["quantity"] = item.Quantity,
                ["price"] = (long)Math.Round(item.Price)
            };
            if (item.Weight is > 0)
            {
                entry["weight"] = item.Weight.Value;
            }

            items.Add(entry);
        }

        return items;
    }

    private static string Cut(string value, int max) => value == null || value.Length <= max ? value : value[..max];

    private static string Blank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static int Int(JsonNode node) => (int)(Long(node) ?? 0);

    private static long? Long(JsonNode node) => node?.GetValueKind() switch
    {
        JsonValueKind.Number => (long)node.GetValue<double>(),
        JsonValueKind.String when long.TryParse(node.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) => value,
        _ => null
    };

    private static DateTimeOffset? Date(JsonNode node) => node?.GetValueKind() switch
    {
        JsonValueKind.String when DateTimeOffset.TryParse(node.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var value)
            && value.Year > 2000 => value.ToUniversalTime(),
        JsonValueKind.Number => DateTimeOffset.FromUnixTimeSeconds((long)node.GetValue<double>()),
        _ => null
    };
}
