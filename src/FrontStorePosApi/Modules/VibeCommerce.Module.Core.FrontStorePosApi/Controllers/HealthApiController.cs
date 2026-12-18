using System;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VibeCommerce.Module.Core.FrontStorePosApi.Controllers;

/// <summary>Reachability check: the app pings it to know whether it is online. No device or sign-in needed.</summary>
[AllowAnonymous]
[Route(Prefix + "/health")]
public class HealthApiController : PosApiControllerBase
{
    [HttpGet]
    public ActionResult<HealthResult> Get() => new HealthResult("ok", DateTimeOffset.UtcNow);
}

public record HealthResult(string Status, DateTimeOffset ServerTime);
