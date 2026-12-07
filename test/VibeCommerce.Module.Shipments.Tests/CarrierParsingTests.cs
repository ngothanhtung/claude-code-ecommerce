using System.Collections.Generic;
using System.Threading.Tasks;
using Moq;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Shipments.Models;
using VibeCommerce.Module.Shipments.Services;
using VibeCommerce.Module.ShippingGhn.Services;
using VibeCommerce.Module.ShippingGrab.Services;
using Xunit;

namespace VibeCommerce.Module.Shipments.Tests;

public class CarrierParsingTests
{
    [Theory]
    [InlineData("Thành phố Hồ Chí Minh", "TP. Hồ Chí Minh")]
    [InlineData("Phường Bến Thành", "Bến Thành")]
    [InlineData("Phường 01", "phuong 1")]
    [InlineData("Tỉnh Đắk Lắk", "Dak Lak")]
    [InlineData("Đặc khu Phú Quốc", "Phú Quốc")]
    public void Place_names_match_across_catalogues(string a, string b) => Assert.Equal(PlaceNames.Normalize(a), PlaceNames.Normalize(b));

    [Theory]
    [InlineData("0901 234 567", "84901234567")]
    [InlineData("+84 90 123 4567", "84901234567")]
    [InlineData("0084901234567", "84901234567")]
    public void Phones_go_to_E164_for_Grab(string phone, string expected) => Assert.Equal(expected, CarrierPhone.ToE164(phone));

    [Theory]
    [InlineData("+84 90 123 4567", "0901234567")]
    [InlineData("0901234567", "0901234567")]
    public void Phones_go_local_for_GHN(string phone, string expected) => Assert.Equal(expected, CarrierPhone.ToLocal(phone));

    [Theory]
    [InlineData("ready_to_pick", ShipmentStatus.Pending)]
    [InlineData("picking", ShipmentStatus.PickingUp)]
    [InlineData("transporting", ShipmentStatus.InTransit)]
    [InlineData("delivering", ShipmentStatus.OutForDelivery)]
    [InlineData("delivered", ShipmentStatus.Delivered)]
    [InlineData("delivery_fail", ShipmentStatus.DeliveryFailed)]
    [InlineData("waiting_to_return", ShipmentStatus.Returning)]
    [InlineData("returned", ShipmentStatus.Returned)]
    [InlineData("cancel", ShipmentStatus.Cancelled)]
    [InlineData("lost", ShipmentStatus.Problem)]
    public void Ghn_statuses_map_to_the_journey(string status, ShipmentStatus expected) => Assert.Equal(expected, GhnStatuses.Map(status));

    [Theory]
    [InlineData("ALLOCATING", ShipmentStatus.Pending)]
    [InlineData("PICKING_UP", ShipmentStatus.PickingUp)]
    [InlineData("IN_DELIVERY", ShipmentStatus.OutForDelivery)]
    [InlineData("COMPLETED", ShipmentStatus.Delivered)]
    [InlineData("RETURNED", ShipmentStatus.Returned)]
    [InlineData("CANCELED", ShipmentStatus.Cancelled)]
    public void Grab_statuses_map_to_the_journey(string status, ShipmentStatus expected) => Assert.Equal(expected, GrabStatuses.Map(status));

    private static IGhnClient Ghn(string webhookToken)
    {
        var client = new Mock<IGhnClient>();
        client.Setup(x => x.GetSettings()).ReturnsAsync(new GhnSettings { Token = "t", ShopId = 1, WebhookToken = webhookToken });
        return client.Object;
    }

    private static CarrierWebhook Webhook(string body, Dictionary<string, string> headers = null, Dictionary<string, string> query = null) => new()
    {
        Body = body,
        Headers = new Dictionary<string, string>(headers ?? [], System.StringComparer.OrdinalIgnoreCase),
        Query = new Dictionary<string, string>(query ?? [], System.StringComparer.OrdinalIgnoreCase)
    };

    [Fact]
    public async Task Ghn_webhook_needs_the_secret_and_reads_status_fee_and_shipper()
    {
        var carrier = new GhnCarrier(Ghn("s3cret"));
        const string body = """
            {"OrderCode":"LBK7GD","Type":"switch_status","Status":"delivering","Time":"2026-12-07T08:30:00Z","TotalFee":33000,
             "Warehouse":"Bưu cục Quận 1","ShipperName":"Nguyễn Văn A","ShipperPhone":"0901234567","Reason":""}
            """;

        var denied = await carrier.ParseWebhook(Webhook(body, query: new() { ["token"] = "wrong" }));
        Assert.Equal(ResultErrors.Forbidden, denied.Error);
        Assert.Equal(ResultErrors.Forbidden, (await new GhnCarrier(Ghn(null)).ParseWebhook(Webhook(body))).Error);

        var parsed = await carrier.ParseWebhook(Webhook(body, query: new() { ["token"] = "s3cret" }));
        Assert.True(parsed.Success);
        var update = parsed.Value;
        Assert.Equal("LBK7GD", update.TrackingNumber);
        Assert.Equal(ShipmentStatus.OutForDelivery, update.Status);
        Assert.Equal("delivering", update.CarrierStatus);
        Assert.Equal(33000, update.Fee);
        Assert.Equal("Bưu cục Quận 1", update.Location);
        Assert.Equal("Nguyễn Văn A", update.Courier.Name);
        Assert.Null(update.Reason);
    }

    [Fact]
    public async Task Ghn_fee_updates_do_not_change_the_journey()
    {
        var carrier = new GhnCarrier(Ghn("k"));
        var parsed = await carrier.ParseWebhook(Webhook("""{"OrderCode":"X1","Type":"update_fee","Status":"picked","TotalFee":41000}""", headers: new() { ["X-Webhook-Token"] = "k" }));
        Assert.True(parsed.Success);
        Assert.Null(parsed.Value.Status);
        Assert.Equal(41000, parsed.Value.Fee);
    }

    [Fact]
    public async Task Grab_webhook_reads_the_driver_and_position()
    {
        var client = new Mock<IGrabClient>();
        client.Setup(x => x.GetSettings()).ReturnsAsync(new GrabSettings { ClientId = "c", ClientSecret = "s", WebhookSecret = "grab-key" });
        var carrier = new GrabCarrier(client.Object);
        const string body = """
            {"deliveryID":"IN-2-0C0H2VWFTJUNHS1K2KQK","status":"IN_DELIVERY","timestamp":1796630400,"trackURL":"https://express.grab.com/track/abc",
             "driver":{"name":"Trần B","phone":"84901112222","licensePlate":"59X1-12345","currentLat":10.7769,"currentLng":106.7009}}
            """;

        Assert.Equal(ResultErrors.Forbidden, (await carrier.ParseWebhook(Webhook(body, headers: new() { ["Authorization"] = "nope" }))).Error);

        var parsed = await carrier.ParseWebhook(Webhook(body, headers: new() { ["Authorization"] = "Bearer grab-key" }));
        Assert.True(parsed.Success);
        var update = parsed.Value;
        Assert.Equal(ShipmentStatus.OutForDelivery, update.Status);
        Assert.Equal("https://express.grab.com/track/abc", update.TrackingUrl);
        Assert.Equal("59X1-12345", update.Courier.Vehicle);
        Assert.Equal(new GeoPoint(10.7769, 106.7009), update.Courier.Location);
        Assert.Equal(1796630400, update.OccurredOn!.Value.ToUnixTimeSeconds());
    }

    [Fact]
    public void Distance_is_in_metres()
    {
        var benThanh = new GeoPoint(10.7725, 106.6980);
        var nhaThoDucBa = new GeoPoint(10.7798, 106.6990);
        Assert.InRange(ShipmentTrackingService.Distance(benThanh, nhaThoDucBa), 780, 840);
    }
}
