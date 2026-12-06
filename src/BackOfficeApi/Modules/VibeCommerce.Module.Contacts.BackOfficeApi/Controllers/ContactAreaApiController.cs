using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Contacts.BackOffice.Services;
using VibeCommerce.Module.Contacts.BackOffice.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Contacts.BackOfficeApi.Controllers;

[Area("Contacts")]
[Authorize]
[Route("api/contact-area")]
public class ContactAreaApiController(IContactAdminService contactService) : Controller
{
    private readonly IContactAdminService _contactService = contactService;

    [HttpGet]
    public async Task<IActionResult> Get() => Json(await _contactService.GetAreas());

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _contactService.GetArea(id) is { } model ? Json(model) : NotFound();

    [RequirePermission(Permissions.ContactsManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] ContactAreaForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        await _contactService.CreateArea(model);
        return Ok();
    }

    [RequirePermission(Permissions.ContactsManage)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] ContactAreaForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _contactService.UpdateArea(id, model), Ok);
    }

    [RequirePermission(Permissions.ContactsManage)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _contactService.DeleteArea(id), () => Json(true));
}
