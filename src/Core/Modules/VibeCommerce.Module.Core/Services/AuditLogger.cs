using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.Services;

/// <summary>Writes <see cref="AuditLog"/> rows. A failure is only logged: auditing never breaks the action itself.</summary>
public interface IAuditLogger
{
    /// <summary>
    /// Records an action of the current user (or of <paramref name="user"/>, e.g. a sign-in before the cookie exists;
    /// <paramref name="email"/> alone for failed sign-ins of unknown accounts), with the client IP.
    /// </summary>
    Task Log(string action, string description = null, string entityType = null, string entityId = null,
        User user = null, string email = null, string request = null, int? statusCode = null);
}

public class AuditLogger(IServiceScopeFactory scopeFactory, IHttpContextAccessor httpContextAccessor, ILogger<AuditLogger> logger) : IAuditLogger
{
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
    private readonly ILogger<AuditLogger> _logger = logger;

    public async Task Log(string action, string description = null, string entityType = null, string entityId = null,
        User user = null, string email = null, string request = null, int? statusCode = null)
    {
        var context = _httpContextAccessor.HttpContext;
        var principal = context?.User;
        long? userId = user?.Id;
        if (userId == null && principal?.Identity?.IsAuthenticated == true && long.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
        {
            userId = id;
        }

        var row = new AuditLog
        {
            UserId = userId,
            UserEmail = Cut(user?.Email ?? email ?? principal?.FindFirstValue(ClaimTypes.Email) ?? principal?.FindFirstValue(ClaimTypes.Name), 450),
            Action = Cut(action, 100),
            EntityType = Cut(entityType, 100),
            EntityId = Cut(entityId, 100),
            Description = Cut(description, 1000),
            Request = Cut(request, 450),
            StatusCode = statusCode,
            IpAddress = Cut(context?.Connection.RemoteIpAddress?.ToString(), 64)
        };

        try
        {
            // Own scope: the row is saved on its own, whatever the request's DbContext holds.
            using var scope = _scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<VibeDbContext>();
            dbContext.Add(row);
            await dbContext.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not write the audit log entry {Action}", action);
        }
    }

    private static string Cut(string text, int length) => text == null || text.Length <= length ? text : text[..length];
}
