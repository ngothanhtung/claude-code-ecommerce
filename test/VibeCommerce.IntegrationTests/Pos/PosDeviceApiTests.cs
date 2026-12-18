using System;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.Pos.Models;
using VibeCommerce.Module.Pos.Services;
using Xunit;
using static VibeCommerce.IntegrationTests.Pos.PosTestHelpers;

namespace VibeCommerce.IntegrationTests.Pos;

/// <summary>"Ghép thiết bị bằng mã một lần" and "Mọi lệnh POS cần thiết bị hợp lệ".</summary>
[Collection(PosCollection.Name)]
public class PosDeviceApiTests(PosApiFactory factory)
{
    [Fact]
    public async Task Pairing_returns_the_secret_once_and_stores_only_its_hash()
    {
        var register = await Register(factory);
        var code = await PairingCode(factory, register.Id);

        // Typed in lower case with a dash: still the same code.
        var response = await PostPair(factory.CreateClientWithIp(), code[..4].ToLowerInvariant() + "-" + code[4..], " PC-QUAY-1 ");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await Json(response);
        var deviceId = body.GetProperty("deviceId").GetInt64();
        var secret = body.GetProperty("secret").GetString()!;
        Assert.True(secret.Length >= 43);
        Assert.Equal(register.Code, body.GetProperty("register").GetProperty("code").GetString());

        await factory.InScope(async services =>
        {
            var db = services.GetRequiredService<VibeDbContext>();
            var device = await db.Set<PosDevice>().AsNoTracking().SingleAsync(x => x.Id == deviceId);
            Assert.Equal("PC-QUAY-1", device.Name);
            Assert.Equal(register.Id, device.RegisterId);
            Assert.Equal(PosRegisterService.Hash(secret), device.SecretHash);
            Assert.DoesNotContain(secret, device.SecretHash);
            Assert.NotNull(device.LastSeenOn);
            var pairing = await db.Set<PosPairingCode>().AsNoTracking().SingleAsync(x => x.RegisterId == register.Id);
            Assert.Equal(deviceId, pairing.DeviceId);
            Assert.NotNull(pairing.UsedOn);
        });
    }

    [Fact]
    public async Task A_used_unknown_or_expired_code_pairs_nothing()
    {
        var register = await Register(factory);
        var used = await PairingCode(factory, register.Id);
        Assert.Equal(HttpStatusCode.OK, (await PostPair(factory.CreateClientWithIp(), used)).StatusCode);

        var expiredRegister = await Register(factory);
        var expired = await PairingCode(factory, expiredRegister.Id);
        await factory.InScope(services => services.GetRequiredService<VibeDbContext>().Set<PosPairingCode>()
            .Where(x => x.RegisterId == expiredRegister.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ExpiresOn, DateTimeOffset.UtcNow.AddSeconds(-1))));

        foreach (var code in new[] { used, "ABCDEFGH", expired })
        {
            var response = await PostPair(factory.CreateClientWithIp(), code);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
            Assert.Equal(PosErrors.PairingCodeInvalid, await Code(response));
        }

        await factory.InScope(async services =>
            Assert.Equal(0, await services.GetRequiredService<VibeDbContext>().Set<PosDevice>().CountAsync(x => x.RegisterId == expiredRegister.Id)));
    }

    [Fact]
    public async Task A_code_of_a_register_taken_out_of_use_no_longer_pairs()
    {
        var register = await Register(factory);
        var code = await PairingCode(factory, register.Id);
        await factory.InScope(services => services.GetRequiredService<IPosRegisterService>()
            .Update(register.Id, new PosRegisterInput(register.Name, register.Code, register.WarehouseId, IsActive: false)));

        var response = await PostPair(factory.CreateClientWithIp(), code);

        Assert.Equal(PosErrors.PairingCodeInvalid, await Code(response));
    }

    [Fact]
    public async Task The_sixth_pairing_attempt_in_a_minute_from_one_address_is_refused()
    {
        var client = factory.CreateClientWithIp("192.0.2.66");
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PostPair(client, "WRONGCDE")).StatusCode);
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, (await PostPair(client, "WRONGCDE")).StatusCode);
        // Another address is not affected.
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PostPair(factory.CreateClientWithIp("192.0.2.67"), "WRONGCDE")).StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("garbage")]
    [InlineData("1.not-the-secret")]
    public async Task Requests_without_a_valid_device_key_are_refused(string header)
    {
        var client = factory.CreateClientWithIp();
        if (header != null)
        {
            client.DefaultRequestHeaders.Add(PosDeviceService.HeaderName, header);
        }

        var response = await client.PostAsJsonAsync("pos/v1/auth/login", new { email = "a@b.vn", password = "x" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(PosErrors.DeviceNotPaired, await Code(response));
    }

    [Fact]
    public async Task A_wrong_secret_for_a_real_device_is_refused()
    {
        var device = await Pair(factory);

        var response = await PostLogin(Client(factory, device with { Secret = device.Secret[..^2] + "xx" }), "a@b.vn");

        Assert.Equal(PosErrors.DeviceNotPaired, await Code(response));
    }

    [Fact]
    public async Task Health_needs_no_device()
    {
        var response = await factory.CreateClientWithIp().GetAsync("pos/v1/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_revoked_device_is_refused_on_its_next_request_even_with_a_valid_token()
    {
        var (device, _, client) = await Cashier(factory);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("pos/v1/auth/me")).StatusCode);

        await factory.InScope(services => services.GetRequiredService<IPosRegisterService>().RevokeDevice(device.DeviceId, TestData.AdminId));

        var response = await client.GetAsync("pos/v1/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(PosErrors.DeviceNotPaired, await Code(response));
    }
}
