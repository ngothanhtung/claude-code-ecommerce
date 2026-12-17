using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Core.BackOffice.Services;

/// <summary>Saves files uploaded from the admin into the media storage (images of rich-text editors go through <see cref="IMediaLibraryAdminService"/>).</summary>
public interface IMediaUploadService
{
    /// <summary>Saves the file under a new unique name (keeping its extension) and returns that name.</summary>
    Task<string> Save(IFormFile file);
}

public class MediaUploadService(IMediaService mediaService) : IMediaUploadService
{
    private readonly IMediaService _mediaService = mediaService;

    public async Task<string> Save(IFormFile file)
    {
        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(OriginalFileName(file))}";
        await _mediaService.SaveMediaAsync(file.OpenReadStream(), fileName, file.ContentType);
        return fileName;
    }

    private static string OriginalFileName(IFormFile file) =>
        ContentDispositionHeaderValue.Parse(file.ContentDisposition).FileName.Value.Trim('"');
}
