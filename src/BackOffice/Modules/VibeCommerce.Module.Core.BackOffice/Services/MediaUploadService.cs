using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Core.BackOffice.Services;

/// <summary>Saves files uploaded from the admin into the media storage.</summary>
public interface IMediaUploadService
{
    /// <summary>Saves the file under a new unique name (keeping its extension) and returns that name.</summary>
    Task<string> Save(IFormFile file);

    /// <summary>
    /// An image inserted from a rich-text editor: only PNG, JPG, GIF and WebP up to 10 MB (it is served from the
    /// store's own origin, so an .html or .svg could run script as the store). Returns its public URL.
    /// </summary>
    Task<Result<string>> SaveEditorImage(IFormFile file);
}

public class MediaUploadService(IMediaService mediaService) : IMediaUploadService
{
    private const long MaxImageBytes = 10 * 1024 * 1024;
    private static readonly string[] AllowedImageExtensions = [".png", ".jpg", ".jpeg", ".gif", ".webp"];

    private readonly IMediaService _mediaService = mediaService;

    public async Task<string> Save(IFormFile file)
    {
        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(OriginalFileName(file))}";
        await _mediaService.SaveMediaAsync(file.OpenReadStream(), fileName, file.ContentType);
        return fileName;
    }

    public async Task<Result<string>> SaveEditorImage(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return Result.Fail<string>("No file was uploaded.");
        }

        if (file.Length > MaxImageBytes)
        {
            return Result.Fail<string>("The image is larger than 10 MB.");
        }

        var extension = Path.GetExtension(OriginalFileName(file)).ToLowerInvariant();
        if (!AllowedImageExtensions.Contains(extension) || !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            return Result.Fail<string>("Only PNG, JPG, GIF and WebP images can be uploaded.");
        }

        var fileName = $"{Guid.NewGuid()}{extension}";
        await _mediaService.SaveMediaAsync(file.OpenReadStream(), fileName, file.ContentType);
        return Result.Ok(_mediaService.GetMediaUrl(fileName));
    }

    private static string OriginalFileName(IFormFile file) =>
        ContentDispositionHeaderValue.Parse(file.ContentDisposition).FileName.Value.Trim('"');
}
