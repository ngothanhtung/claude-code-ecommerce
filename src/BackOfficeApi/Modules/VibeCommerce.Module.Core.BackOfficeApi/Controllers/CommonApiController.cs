using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Core.BackOffice.Services;

namespace VibeCommerce.Module.Core.BackOfficeApi.Controllers;

[Area("Core")]
[Authorize]
[Route("api/common")]
public class CommonApiController(IMediaLibraryAdminService mediaLibrary) : Controller
{
    private const long MaxUploadBytes = 210L * 1024 * 1024;

    private readonly IMediaLibraryAdminService _mediaLibrary = mediaLibrary;

    /// <summary>
    /// Images for the rich-text editors, saved into the image library (any staff member who edits rich text may upload):
    /// up to 20 PNG, JPG, GIF or WebP files of ≤ 10 MB in form field <c>files</c>; <c>source</c> = the editor's library
    /// source (see <c>MediaLibrarySources</c>). Returns the new library items.
    /// </summary>
    [HttpPost("upload")]
    [RequestSizeLimit(MaxUploadBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
    public async Task<IActionResult> Upload([FromForm] List<IFormFile> files, [FromQuery] string source) =>
        this.ToActionResult(await _mediaLibrary.Upload(files, source), items => Ok(items));
}
