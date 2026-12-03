using Microsoft.AspNetCore.Mvc;

namespace VibeCommerce.Module.Core.FrontStoreApi.Controllers
{
    /// <summary>
    /// Base of the headless storefront API (routes under <see cref="Prefix"/>): JSON only, ProblemDetails errors
    /// (from [ApiController]), absolute media URLs because clients run on other origins.
    /// </summary>
    [ApiController]
    [Produces("application/json")]
    public abstract class StoreApiControllerBase : ControllerBase
    {
        public const string Prefix = "store/v1";

        /// <summary>
        /// A business rule failure as ProblemDetails with a stable <c>code</c> extension clients can switch on
        /// (e.g. "out-of-stock") and a localized <c>title</c> they can show.
        /// </summary>
        protected ObjectResult Failure(string code, string message = null, int status = 422)
        {
            var problem = ProblemDetailsFactory.CreateProblemDetails(HttpContext, statusCode: status, title: string.IsNullOrEmpty(message) ? code : message);
            problem.Extensions["code"] = code;
            return new ObjectResult(problem) { StatusCode = status, ContentTypes = { "application/problem+json" } };
        }

        /// <summary>Media URLs are site-relative ("/user-content/a.jpg"); headless clients need absolute ones.</summary>
        protected string AbsoluteUrl(string url)
        {
            if (string.IsNullOrEmpty(url) || !url.StartsWith('/') || url.StartsWith("//"))
            {
                return url;
            }

            return $"{Request.Scheme}://{Request.Host}{Request.PathBase}{url}";
        }
    }
}
