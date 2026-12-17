using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Net.Http.Headers;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Core.BackOffice.Services;

/// <summary>
/// The image library of the rich-text editors: browse (newest first, search by name/alt text, filter by source),
/// upload, rename, find where an image is used and delete it (only when nothing uses it; the file goes too).
/// </summary>
public interface IMediaLibraryAdminService
{
    Task<MediaLibraryPage> List(MediaLibraryQuery query);

    Task<Result<MediaLibraryItemVm>> Get(long id);

    /// <summary>Up to <see cref="MediaLibraryAdminService.MaxFilesPerUpload"/> PNG, JPG, GIF or WebP images of ≤ 10 MB each, all or none.</summary>
    Task<Result<IReadOnlyList<MediaLibraryItemVm>>> Upload(IReadOnlyList<IFormFile> files, string source);

    Task<Result<MediaLibraryItemVm>> Update(long id, MediaLibraryUpdateForm form);

    Task<Result<IReadOnlyList<MediaUsage>>> Usages(long id);

    Task<Result> Delete(long id);
}

public class MediaLibraryAdminService(
    IRepository<MediaLibraryItem> repository,
    IMediaService mediaService,
    IEnumerable<IMediaUsageProvider> usageProviders,
    IBackOfficeContext backOfficeContext,
    ILogger<MediaLibraryAdminService> logger) : IMediaLibraryAdminService
{
    public const int MaxFilesPerUpload = 20;
    public const int MaxPageSize = 100;
    private const long MaxImageBytes = 10 * 1024 * 1024;
    private static readonly string[] AllowedImageExtensions = [".png", ".jpg", ".jpeg", ".gif", ".webp"];

    private readonly IRepository<MediaLibraryItem> _repository = repository;
    private readonly IMediaService _mediaService = mediaService;
    private readonly IEnumerable<IMediaUsageProvider> _usageProviders = usageProviders;
    private readonly IBackOfficeContext _backOfficeContext = backOfficeContext;
    private readonly ILogger<MediaLibraryAdminService> _logger = logger;

    public async Task<MediaLibraryPage> List(MediaLibraryQuery query)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);
        var items = _repository.Query();

        var sources = (query.Source ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (sources.Length > 0)
        {
            items = items.Where(x => sources.Contains(x.Source));
        }

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            items = items.WhereContainsTextInAny(query.Q.Trim(), x => x.Title, x => x.Alt, x => x.OriginalName);
        }

        var total = await items.CountAsync();
        var rows = await items
            .OrderByDescending(x => x.CreatedOn).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();
        return new MediaLibraryPage([.. rows.Select(ToVm)], total);
    }

    public async Task<Result<MediaLibraryItemVm>> Get(long id)
    {
        var item = await _repository.Query().FirstOrDefaultAsync(x => x.Id == id);
        return item == null ? Result.Fail<MediaLibraryItemVm>(ResultErrors.NotFound) : Result.Ok(ToVm(item));
    }

    public async Task<Result<IReadOnlyList<MediaLibraryItemVm>>> Upload(IReadOnlyList<IFormFile> files, string source)
    {
        source = string.IsNullOrWhiteSpace(source) ? MediaLibrarySources.Library : source.Trim();
        if (!MediaLibrarySources.All.Contains(source))
        {
            return Result.Fail<IReadOnlyList<MediaLibraryItemVm>>("Nguồn ảnh không hợp lệ.");
        }

        var valid = files?.Where(x => x is { Length: > 0 }).ToList() ?? [];
        if (valid.Count == 0)
        {
            return Result.Fail<IReadOnlyList<MediaLibraryItemVm>>("Chưa chọn ảnh để tải lên.");
        }

        if (valid.Count > MaxFilesPerUpload)
        {
            return Result.Fail<IReadOnlyList<MediaLibraryItemVm>>($"Mỗi lần tải tối đa {MaxFilesPerUpload} ảnh.");
        }

        foreach (var file in valid)
        {
            var name = OriginalFileName(file);
            if (file.Length > MaxImageBytes)
            {
                return Result.Fail<IReadOnlyList<MediaLibraryItemVm>>($"Ảnh {name} lớn hơn 10 MB.");
            }

            if (!AllowedImageExtensions.Contains(Path.GetExtension(name).ToLowerInvariant())
                || !(file.ContentType ?? string.Empty).StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            {
                return Result.Fail<IReadOnlyList<MediaLibraryItemVm>>($"{name}: chỉ tải lên được ảnh PNG, JPG, GIF hoặc WebP.");
            }
        }

        var user = await _backOfficeContext.GetUser();
        var saved = new List<MediaLibraryItem>();
        try
        {
            foreach (var file in valid)
            {
                var name = OriginalFileName(file);
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(name).ToLowerInvariant()}";
                await using (var stream = file.OpenReadStream())
                {
                    await _mediaService.SaveMediaAsync(stream, fileName, file.ContentType);
                }

                var item = new MediaLibraryItem
                {
                    FileName = fileName,
                    OriginalName = Truncate(name, 450),
                    Title = Truncate(Path.GetFileNameWithoutExtension(name), 450) is { Length: > 0 } title ? title : fileName,
                    MimeType = Truncate(file.ContentType, 100),
                    FileSize = file.Length,
                    Source = source,
                    CreatedById = user?.Id,
                    CreatedByName = Truncate(user?.FullName ?? user?.Email, 450)
                };
                saved.Add(item);
                _repository.Add(item);
            }

            await _repository.SaveChangesAsync();
        }
        catch
        {
            // Nothing is half-saved: files written before the failure are removed again.
            foreach (var item in saved)
            {
                await DeleteFileQuietly(item.FileName);
            }

            throw;
        }

        return Result.Ok<IReadOnlyList<MediaLibraryItemVm>>([.. saved.Select(ToVm)]);
    }

    public async Task<Result<MediaLibraryItemVm>> Update(long id, MediaLibraryUpdateForm form)
    {
        var item = await _repository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (item == null)
        {
            return Result.Fail<MediaLibraryItemVm>(ResultErrors.NotFound);
        }

        var title = form?.Title?.Trim();
        if (string.IsNullOrEmpty(title))
        {
            return Result.Fail<MediaLibraryItemVm>("Nhập tên ảnh.");
        }

        item.Title = Truncate(title, 450);
        item.Alt = string.IsNullOrWhiteSpace(form.Alt) ? null : Truncate(form.Alt.Trim(), 450);
        await _repository.SaveChangesAsync();
        return Result.Ok(ToVm(item));
    }

    public async Task<Result<IReadOnlyList<MediaUsage>>> Usages(long id)
    {
        var fileName = await _repository.Query().Where(x => x.Id == id).Select(x => x.FileName).FirstOrDefaultAsync();
        if (fileName == null)
        {
            return Result.Fail<IReadOnlyList<MediaUsage>>(ResultErrors.NotFound);
        }

        return Result.Ok(await FindUsages(fileName));
    }

    public async Task<Result> Delete(long id)
    {
        var item = await _repository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (item == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        var usages = await FindUsages(item.FileName);
        if (usages.Count > 0)
        {
            return Result.Fail($"Ảnh đang được dùng ở {usages.Count} nơi, hãy gỡ ảnh khỏi nội dung đó trước khi xoá.");
        }

        _repository.Remove(item);
        await _repository.SaveChangesAsync();
        await DeleteFileQuietly(item.FileName);
        return Result.Ok();
    }

    private async Task<IReadOnlyList<MediaUsage>> FindUsages(string fileName)
    {
        var usages = new List<MediaUsage>();
        foreach (var provider in _usageProviders)
        {
            usages.AddRange(await provider.FindUsages(fileName));
        }

        return usages;
    }

    private async Task DeleteFileQuietly(string fileName)
    {
        try
        {
            await _mediaService.DeleteMediaAsync(fileName);
        }
        catch (Exception ex)
        {
            // The row is gone; a file left behind only takes space.
            _logger.LogWarning(ex, "Could not delete library image file {FileName}", fileName);
        }
    }

    private MediaLibraryItemVm ToVm(MediaLibraryItem x) => new(
        x.Id, _mediaService.GetMediaUrl(x.FileName), x.FileName, x.Title, x.OriginalName, x.Alt, x.MimeType, x.FileSize, x.Source, x.CreatedByName, x.CreatedOn);

    private static string OriginalFileName(IFormFile file)
    {
        var name = file.FileName;
        if (!string.IsNullOrEmpty(file.ContentDisposition) && ContentDispositionHeaderValue.TryParse(file.ContentDisposition, out var header))
        {
            name = header.FileName.Value?.Trim('"') ?? name;
        }

        return Path.GetFileName(name ?? string.Empty);
    }

    private static string Truncate(string value, int max) =>
        value == null || value.Length <= max ? value : value[..max];
}
