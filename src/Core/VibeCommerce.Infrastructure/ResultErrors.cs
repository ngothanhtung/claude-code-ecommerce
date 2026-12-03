namespace VibeCommerce.Infrastructure;

/// <summary>
/// Error codes a service puts in <see cref="Result.Error"/> when the failure is not a message for the user:
/// API controllers map them to HTTP statuses (<c>Web.ResultActionExtensions.ToActionResult</c>). Any other
/// error text is a message shown to the user (HTTP 400 <c>{ error }</c>).
/// </summary>
public static class ResultErrors
{
    public const string NotFound = "not-found";

    public const string Forbidden = "forbidden";
}
