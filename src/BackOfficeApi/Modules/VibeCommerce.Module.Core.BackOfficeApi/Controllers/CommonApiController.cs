using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.BackOffice.ViewModels;

namespace VibeCommerce.Module.Core.BackOfficeApi.Controllers;

[Area("Core")]
[Authorize(Roles = "admin")]
[Route("api/common")]
public class CommonApiController(IMediaUploadService mediaUpload) : Controller
{
    private readonly IMediaUploadService _mediaUpload = mediaUpload;

    /// <summary>An image inserted from a rich-text editor (PNG, JPG, GIF, WebP up to 10 MB); returns its URL.</summary>
    [HttpPost("upload")]
    public async Task<IActionResult> UploadFile(IFormFile file) =>
        this.ToActionResult(await _mediaUpload.SaveEditorImage(file), url => Ok(url));
}
