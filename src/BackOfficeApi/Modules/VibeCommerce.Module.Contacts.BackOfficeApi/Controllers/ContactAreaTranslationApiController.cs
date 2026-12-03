using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Contacts.BackOffice.Services;
using VibeCommerce.Module.Contacts.BackOffice.ViewModels;

namespace VibeCommerce.Module.Contacts.BackOfficeApi.Controllers;

[Area("Contacts")]
[Authorize(Roles = "admin")]
[Route("api/contact-area-translations")]
public class ContactAreaTranslationApiController(IContactAdminService contactService) : Controller
{
    private readonly IContactAdminService _contactService = contactService;

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id, string culture) =>
        await _contactService.GetAreaTranslation(id, culture) is { } model ? Ok(model) : NotFound();

    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, string culture, [FromBody] ContactAreaTranslationForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _contactService.SaveAreaTranslation(id, culture, model), Accepted);
    }
}
