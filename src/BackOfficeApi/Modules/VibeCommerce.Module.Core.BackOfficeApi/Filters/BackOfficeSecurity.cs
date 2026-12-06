using System;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Core.BackOfficeApi.Filters;

/// <summary>Rate limiting policies of the back-office host.</summary>
public static class BackOfficeRateLimits
{
    /// <summary>Sign-in, two-step code, password reset and account security endpoints: few requests per client IP.</summary>
    public const string Auth = "backoffice-auth";
}

/// <summary>The controller writes its own audit log entries (sign-in, passwords): <see cref="AuditLogFilter"/> skips it.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class SkipAuditLogAttribute : Attribute;

/// <summary>Reachable before the staff member turned on two-step sign-in when the store requires it (session, account security).</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class AllowWithoutTwoFactorAttribute : Attribute;

/// <summary>
/// Global filter of the back-office host: records every change made through the admin API (non-GET requests except list
/// reads posted as JSON) with its status code, the staff member and IP. Request bodies are never stored.
/// </summary>
public sealed partial class AuditLogFilter(IAuditLogger auditLogger) : IAsyncActionFilter
{
    private readonly IAuditLogger _auditLogger = auditLogger;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var executed = await next();

        var http = context.HttpContext;
        var request = http.Request;
        if (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) || HttpMethods.IsOptions(request.Method)
            || ReadRoute().IsMatch(request.Path.Value ?? "")
            || http.User.Identity?.IsAuthenticated != true
            || context.ActionDescriptor is not ControllerActionDescriptor action
            || action.ControllerTypeInfo.IsDefined(typeof(SkipAuditLogAttribute)) || action.MethodInfo.IsDefined(typeof(SkipAuditLogAttribute)))
        {
            return;
        }

        int status;
        if (executed.Exception != null && !executed.ExceptionHandled)
        {
            status = StatusCodes.Status500InternalServerError;
        }
        else
        {
            status = (executed.Result as IStatusCodeActionResult)?.StatusCode ?? http.Response.StatusCode;
        }

        var area = Kebab(action.ControllerName.EndsWith("Api", StringComparison.Ordinal) ? action.ControllerName[..^3] : action.ControllerName);
        var entityId = context.RouteData.Values.TryGetValue("id", out var id) ? Convert.ToString(id, System.Globalization.CultureInfo.InvariantCulture) : null;
        await _auditLogger.Log($"{area}.{Kebab(action.ActionName)}", entityType: area, entityId: entityId,
            request: $"{request.Method} {request.Path}", statusCode: status);
    }

    private static string Kebab(string name) => KebabBoundary().Replace(name, "$1-$2").ToLowerInvariant();

    [GeneratedRegex("/(grid|export)$")]
    private static partial Regex ReadRoute();

    [GeneratedRegex("([a-z0-9])([A-Z])")]
    private static partial Regex KebabBoundary();
}

/// <summary>
/// When setting <c>Security.RequireStaffTwoFactor</c> is on, staff without two-step sign-in only reach the endpoints marked
/// <see cref="AllowWithoutTwoFactorAttribute"/>; others answer 403 <c>{ error, code: "two-factor-required" }</c> and the
/// admin app opens the account security page.
/// </summary>
public sealed class TwoFactorRequiredFilter(IConfiguration configuration, UserManager<User> userManager) : IAsyncActionFilter
{
    public const string Code = "two-factor-required";

    private readonly IConfiguration _configuration = configuration;
    private readonly UserManager<User> _userManager = userManager;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.HttpContext.User.Identity?.IsAuthenticated == true
            && SecuritySettings.Read(_configuration).RequireStaffTwoFactor
            && context.ActionDescriptor is ControllerActionDescriptor action
            && !action.ControllerTypeInfo.IsDefined(typeof(AllowWithoutTwoFactorAttribute)) && !action.MethodInfo.IsDefined(typeof(AllowWithoutTwoFactorAttribute))
            && await _userManager.GetUserAsync(context.HttpContext.User) is { TwoFactorEnabled: false })
        {
            context.Result = new ObjectResult(new { error = "Cửa hàng yêu cầu bật xác thực hai bước trước khi dùng trang quản trị.", code = Code })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
            return;
        }

        await next();
    }
}
