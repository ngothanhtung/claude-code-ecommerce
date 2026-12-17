using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Core.BackOfficeApi.Controllers;

/// <summary>
/// The rich-text editors' image library. Every staff member may browse it (the editor's picker); uploads go through
/// <c>POST api/common/upload</c>; renaming and deleting need <see cref="Permissions.MediaManage"/>.
/// </summary>
[Area("Core")]
[Authorize]
[Route("api/media")]
public class MediaLibraryApiController(IMediaLibraryAdminService mediaLibrary) : Controller
{
    private readonly IMediaLibraryAdminService _mediaLibrary = mediaLibrary;

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] MediaLibraryQuery query) => Ok(await _mediaLibrary.List(query));

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Get(long id) => this.ToActionResult(await _mediaLibrary.Get(id), item => Ok(item));

    [HttpGet("{id:long}/usages")]
    public async Task<IActionResult> Usages(long id) => this.ToActionResult(await _mediaLibrary.Usages(id), usages => Ok(usages));

    [HttpPut("{id:long}")]
    [RequirePermission(Permissions.MediaManage)]
    public async Task<IActionResult> Update(long id, [FromBody] MediaLibraryUpdateForm form) =>
        this.ToActionResult(await _mediaLibrary.Update(id, form), item => Ok(item));

    [HttpDelete("{id:long}")]
    [RequirePermission(Permissions.MediaManage)]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _mediaLibrary.Delete(id), () => NoContent());
}
