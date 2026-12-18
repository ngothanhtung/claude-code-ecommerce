using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Core.FrontStorePosApi.Controllers;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Pos.Services;

namespace VibeCommerce.Module.Pos.FrontStorePosApi.Controllers;

public record CreateCustomerRequest(string FullName, string Phone, string Email);

/// <summary>Customers the cashier sells to: search and quick creation (no customer picked = "Khách lẻ").</summary>
[Authorize]
[Route(Prefix + "/customers")]
public class PosCustomerApiController(IPosCustomerService customers, IAuditLogger audit) : PosApiControllerBase
{
    private readonly IPosCustomerService _customers = customers;
    private readonly IAuditLogger _audit = audit;

    /// <summary>By phone (account or address book), email (text with "@") or name; at most 20.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IList<PosCustomer>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] string q) => Ok(await _customers.Search(q));

    /// <summary>Name and phone, email optional (a customer without email never gets emails).</summary>
    [HttpPost]
    [ProducesResponseType(typeof(PosCustomer), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(CreateCustomerRequest request)
    {
        var result = await _customers.Create(new PosCustomerInput(request.FullName, request.Phone, request.Email));
        if (!result.Success)
        {
            return PosFailure(result.Error);
        }

        await _audit.Log("pos.customer.create", result.Value.FullName, "User", result.Value.Id.ToString(CultureInfo.InvariantCulture));
        return StatusCode(StatusCodes.Status201Created, result.Value);
    }
}
