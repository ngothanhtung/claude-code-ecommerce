using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Security;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Core.BackOfficeApi.Controllers;

/// <summary>Security settings of the back office (staff page).</summary>
[Area("Core")]
[RequirePermission(Permissions.StaffView)]
[Route("api/security/settings")]
public class SecurityApiController(ISecurityAdminService securityService) : Controller
{
    private readonly ISecurityAdminService _securityService = securityService;

    [HttpGet]
    public IActionResult Get() => Json(_securityService.GetSettings());

    [RequirePermission(Permissions.StaffManage)]
    [HttpPut]
    public async Task<IActionResult> Put([FromBody] SecuritySettings model) => this.ToActionResult(await _securityService.SaveSettings(model), NoContent);
}

/// <summary>Audit log: sign-ins and changes made in the back office.</summary>
[Area("Core")]
[RequirePermission(Permissions.AuditLogView)]
[Route("api/audit-logs")]
public class AuditLogApiController(ISecurityAdminService securityService) : Controller
{
    private readonly ISecurityAdminService _securityService = securityService;

    [HttpPost("grid")]
    public IActionResult Grid([FromBody] SmartTableParam param) => Json(_securityService.GetAuditLog(param));
}
