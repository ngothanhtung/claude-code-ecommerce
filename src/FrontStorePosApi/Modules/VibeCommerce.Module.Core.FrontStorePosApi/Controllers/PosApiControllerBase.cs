using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Pos.Services;

namespace VibeCommerce.Module.Core.FrontStorePosApi.Controllers;

/// <summary>
/// Base of the cash register API (routes under <see cref="Prefix"/>): JSON only, ProblemDetails errors (from [ApiController])
/// with a stable <c>code</c>, absolute media URLs because the desktop app is not on the API's origin.
/// </summary>
[ApiController]
[Produces("application/json")]
public abstract class PosApiControllerBase : ControllerBase
{
    public const string Prefix = "pos/v1";

    /// <summary>
    /// A business rule failure as ProblemDetails with a stable <c>code</c> extension the app switches on
    /// (e.g. "pos-out-of-stock") and a localized <c>title</c> it can show.
    /// </summary>
    protected ObjectResult Failure(string code, string message = null, int status = 422)
    {
        var problem = ProblemDetailsFactory.CreateProblemDetails(HttpContext, statusCode: status, title: string.IsNullOrEmpty(message) ? code : message);
        problem.Extensions["code"] = code;
        return new ObjectResult(problem) { StatusCode = status, ContentTypes = { "application/problem+json" } };
    }

    /// <summary>The signed-in cashier's account id (every action but pairing/health/sign-in needs a cashier).</summary>
    protected long CashierId => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!, CultureInfo.InvariantCulture);

    /// <summary>
    /// A failed service result: <see cref="ResultErrors.NotFound"/> → 404, <see cref="ResultErrors.Forbidden"/> → 403,
    /// a <see cref="PosErrors"/> code → 422 with its message.
    /// </summary>
    protected ObjectResult PosFailure(string error) => error switch
    {
        ResultErrors.NotFound => Failure("not-found", "Không tìm thấy.", 404),
        ResultErrors.Forbidden => Failure("forbidden", "Không có quyền.", 403),
        _ => Failure(error, PosErrors.Describe(error))
    };

    /// <summary>Media URLs are site-relative ("/user-content/a.jpg"); the app needs absolute ones.</summary>
    protected string AbsoluteUrl(string url)
    {
        if (string.IsNullOrEmpty(url) || !url.StartsWith('/') || url.StartsWith("//"))
        {
            return url;
        }

        return $"{Request.Scheme}://{Request.Host}{Request.PathBase}{url}";
    }
}
