using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.Security;
using VibeCommerce.Module.Pos.Models;
using VibeCommerce.Module.Pos.Services;
using Xunit;

namespace VibeCommerce.IntegrationTests.Pos;

public record PairedDevice(long DeviceId, string Secret, long RegisterId)
{
    public string Header => $"{DeviceId}.{Secret}";
}

public record Tokens(string AccessToken, string RefreshToken);

/// <summary>Cash register set-up for the API tests: registers, pairing, staff accounts with permissions, sign-in.</summary>
public static class PosTestHelpers
{
    public const string Password = "Thu-ngan-2026";

    public static async Task<PosRegister> Register(PosApiFactory factory, long? warehouseId = null) =>
        await factory.InScope(async services =>
        {
            var db = services.GetRequiredService<VibeDbContext>();
            var warehouse = warehouseId ?? (await TestData.Warehouse(db)).Id;
            var result = await services.GetRequiredService<IPosRegisterService>()
                .Create(new PosRegisterInput("Quầy thử", TestData.Unique("Q").ToUpperInvariant()[..12], warehouse));
            Assert.True(result.Success, result.Error);
            return result.Value;
        });

    public static Task<string> PairingCode(PosApiFactory factory, long registerId) =>
        factory.InScope(async services =>
            (await services.GetRequiredService<IPosRegisterService>().CreatePairingCode(registerId, TestData.AdminId)).Value.Code);

    public static Task<HttpResponseMessage> PostPair(HttpClient client, string code, string name = "PC-QUAY-1") =>
        client.PostAsJsonAsync("pos/v1/devices/pair", new { code, deviceName = name });

    public static async Task<PairedDevice> Pair(PosApiFactory factory, long? registerId = null)
    {
        registerId ??= (await Register(factory)).Id;
        var response = await PostPair(factory.CreateClientWithIp(), await PairingCode(factory, registerId.Value));
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        var body = await Json(response);
        return new PairedDevice(body.GetProperty("deviceId").GetInt64(), body.GetProperty("secret").GetString(), registerId.Value);
    }

    /// <summary>An active staff account whose role grants <paramref name="permissions"/> (role made for it).</summary>
    public static Task<User> Staff(PosApiFactory factory, params string[] permissions) =>
        Account(factory, AccountType.Staff, permissions);

    public static Task<User> Account(PosApiFactory factory, AccountType type, params string[] permissions) =>
        factory.InScope(async services =>
        {
            var users = services.GetRequiredService<UserManager<User>>();
            var roles = services.GetRequiredService<RoleManager<Role>>();
            var email = TestData.Unique("staff") + "@shop.vn";
            var user = new User { UserName = email, Email = email, FullName = "Thu ngân thử", AccountType = type, EmailConfirmed = true };
            AssertOk(await users.CreateAsync(user, Password));
            if (type == AccountType.Staff)
            {
                var role = new Role { Name = TestData.Unique("role"), Scope = AccountType.Staff };
                AssertOk(await roles.CreateAsync(role));
                foreach (var permission in permissions)
                {
                    AssertOk(await roles.AddClaimAsync(role, new Claim(PermissionNames.ClaimType, permission)));
                }

                AssertOk(await users.AddToRoleAsync(user, role.Name!));
            }

            services.GetRequiredService<IPermissionService>().Invalidate();
            return user;
        });

    /// <summary>Takes every permission away from the account's roles.</summary>
    public static Task RemovePermissions(PosApiFactory factory, long userId) =>
        factory.InScope(async services =>
        {
            var users = services.GetRequiredService<UserManager<User>>();
            var roles = services.GetRequiredService<RoleManager<Role>>();
            var user = await users.FindByIdAsync(userId.ToString());
            foreach (var name in await users.GetRolesAsync(user!))
            {
                var role = await roles.FindByNameAsync(name);
                foreach (var claim in (await roles.GetClaimsAsync(role!)).Where(x => x.Type == PermissionNames.ClaimType))
                {
                    await roles.RemoveClaimAsync(role!, claim);
                }
            }

            services.GetRequiredService<IPermissionService>().Invalidate();
        });

    public static HttpClient Client(PosApiFactory factory, PairedDevice device, string accessToken = null)
    {
        var client = factory.CreateClientWithIp();
        if (device != null)
        {
            client.DefaultRequestHeaders.Add(PosDeviceService.HeaderName, device.Header);
        }

        if (accessToken != null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return client;
    }

    public static Task<HttpResponseMessage> PostLogin(HttpClient client, string email, string password = Password) =>
        client.PostAsJsonAsync("pos/v1/auth/login", new { email, password });

    public static async Task<Tokens> SignIn(PosApiFactory factory, PairedDevice device, User user)
    {
        var response = await PostLogin(Client(factory, device), user.Email!);
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        return await ReadTokens(response);
    }

    public static async Task<Tokens> ReadTokens(HttpResponseMessage response)
    {
        var body = await Json(response);
        return new Tokens(body.GetProperty("accessToken").GetString(), body.GetProperty("refreshToken").GetString());
    }

    /// <summary>A paired device and a signed-in cashier (pos.sell) on it.</summary>
    public static async Task<(PairedDevice Device, User Cashier, HttpClient Client)> Cashier(PosApiFactory factory, long? registerId = null, params string[] extraPermissions)
    {
        var device = await Pair(factory, registerId);
        var cashier = await Staff(factory, [PosPermissionsSell, .. extraPermissions]);
        var tokens = await SignIn(factory, device, cashier);
        return (device, cashier, Client(factory, device, tokens.AccessToken));
    }

    public const string PosPermissionsSell = VibeCommerce.Module.Pos.Security.PosPermissions.Sell;

    public static async Task<JsonElement> Json(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

    /// <summary>The <c>code</c> of a ProblemDetails answer.</summary>
    public static async Task<string> Code(HttpResponseMessage response) =>
        (await Json(response)).TryGetProperty("code", out var code) ? code.GetString() : null;

    /// <summary>Current TOTP code (RFC 6238, SHA-1, 30 s, 6 digits) of a base32 authenticator key.</summary>
    public static string Totp(string base32Key)
    {
        var key = Base32(base32Key);
        var counter = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;
        var bytes = BitConverter.GetBytes(counter);
        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(bytes);
        }

        var hash = HMACSHA1.HashData(key, bytes);
        var offset = hash[^1] & 0x0F;
        var value = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        return (value % 1_000_000).ToString("D6");
    }

    private static byte[] Base32(string text)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        text = text.TrimEnd('=').ToUpperInvariant();
        var output = new byte[text.Length * 5 / 8];
        int buffer = 0, bits = 0, index = 0;
        foreach (var c in text)
        {
            buffer = (buffer << 5) | alphabet.IndexOf(c);
            bits += 5;
            if (bits >= 8)
            {
                output[index++] = (byte)(buffer >> (bits - 8));
                bits -= 8;
            }
        }

        return output;
    }

    private static void AssertOk(IdentityResult result) => Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(x => x.Description)));
}
