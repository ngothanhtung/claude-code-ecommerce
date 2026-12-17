using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using MockQueryable.Moq;
using Moq;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using Xunit;

namespace VibeCommerce.Module.Core.Tests.Services;

public class MediaLibraryAdminServiceTests
{
    private readonly List<MediaLibraryItem> _rows = [];
    private readonly Mock<IRepository<MediaLibraryItem>> _repository = new();
    private readonly Mock<IMediaService> _media = new();
    private readonly Mock<IMediaUsageProvider> _usages = new();

    public MediaLibraryAdminServiceTests()
    {
        _repository.Setup(x => x.Query()).Returns(() => _rows.BuildMock());
        _repository.Setup(x => x.Add(It.IsAny<MediaLibraryItem>())).Callback<MediaLibraryItem>(_rows.Add);
        _repository.Setup(x => x.Remove(It.IsAny<MediaLibraryItem>())).Callback<MediaLibraryItem>(x => _rows.Remove(x));
        _media.Setup(x => x.GetMediaUrl(It.IsAny<string>())).Returns<string>(name => "/user-content/" + name);
        _usages.Setup(x => x.FindUsages(It.IsAny<string>())).ReturnsAsync([]);
    }

    private MediaLibraryAdminService CreateService()
    {
        var context = new Mock<IBackOfficeContext>();
        context.Setup(x => x.GetUser()).ReturnsAsync(new User { Id = 7, FullName = "Admin" });
        return new MediaLibraryAdminService(_repository.Object, _media.Object, [_usages.Object], context.Object, NullLogger<MediaLibraryAdminService>.Instance);
    }

    private static IFormFile Image(string name, string contentType = "image/png", int length = 16) =>
        new FormFile(new MemoryStream(new byte[length]), 0, length, "files", name) { Headers = new HeaderDictionary(), ContentType = contentType };

    private static MediaLibraryItem Row(long id, string title, string source, int minutesAgo = 0)
    {
        var row = new MediaLibraryItem { FileName = $"{Guid.NewGuid()}.png", Title = title, Source = source, CreatedOn = DateTimeOffset.UtcNow.AddMinutes(-minutesAgo) };
        typeof(EntityBaseWithTypedId<long>).GetProperty(nameof(EntityBaseWithTypedId<long>.Id))!.SetValue(row, id);
        return row;
    }

    [Fact]
    public async Task Upload_SavesTheFilesAndRowsUnderTheSource()
    {
        var result = await CreateService().Upload([Image("Áo thun.png"), Image("banner.webp", "image/webp")], "products");

        Assert.True(result.Success, result.Error);
        Assert.Equal(2, result.Value.Count);
        Assert.Equal("Áo thun", result.Value[0].Title);
        Assert.All(_rows, row => Assert.Equal("products", row.Source));
        Assert.All(_rows, row => Assert.Equal(7, row.CreatedById));
        Assert.EndsWith(".webp", _rows[1].FileName);
        _media.Verify(x => x.SaveMediaAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>()), Times.Exactly(2));
        _repository.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Theory]
    [InlineData("drawing.svg", "image/svg+xml")]
    [InlineData("page.html", "text/html")]
    [InlineData("fake.png", "text/html")]
    public async Task Upload_RefusesFilesThatAreNotAllowedImages(string name, string contentType)
    {
        var result = await CreateService().Upload([Image("ok.png"), Image(name, contentType)], "library");

        Assert.False(result.Success);
        Assert.Empty(_rows);
        _media.Verify(x => x.SaveMediaAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Upload_RefusesAnUnknownSource()
    {
        var result = await CreateService().Upload([Image("ok.png")], "../other");

        Assert.False(result.Success);
        Assert.Empty(_rows);
    }

    [Fact]
    public async Task List_FiltersBySources_NewestFirst_AndPages()
    {
        _rows.AddRange([Row(1, "Áo khoác", "products", 10), Row(2, "Áo thun", "products", 5), Row(3, "Tin", "news", 1), Row(4, "Trang", "pages", 3)]);
        var service = CreateService();

        var products = await service.List(new MediaLibraryQuery { Source = "products, pages" });
        var second = await service.List(new MediaLibraryQuery { PageSize = 2, Page = 2 });

        Assert.Equal(3, products.Total);
        Assert.Equal([4L, 2L, 1L], products.Items.Select(x => x.Id));
        Assert.Equal(4, second.Total);
        Assert.Equal([2L, 1L], second.Items.Select(x => x.Id));
        Assert.Equal("/user-content/" + _rows[0].FileName, products.Items[^1].Url);
    }

    [Fact]
    public async Task Delete_RefusesWhileTheImageIsUsed()
    {
        var row = Row(1, "Ảnh", "pages");
        _rows.Add(row);
        _usages.Setup(x => x.FindUsages(row.FileName)).ReturnsAsync([new MediaUsage("page", 4, "Giới thiệu")]);

        var result = await CreateService().Delete(1);

        Assert.False(result.Success);
        Assert.Single(_rows);
        _media.Verify(x => x.DeleteMediaAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Delete_RemovesTheRowAndTheFile()
    {
        var row = Row(1, "Ảnh", "library");
        _rows.Add(row);

        var result = await CreateService().Delete(1);

        Assert.True(result.Success, result.Error);
        Assert.Empty(_rows);
        _media.Verify(x => x.DeleteMediaAsync(row.FileName), Times.Once);
    }

    [Fact]
    public async Task Update_NeedsATitle_AndOnlyChangesTitleAndAlt()
    {
        var row = Row(1, "Ảnh cũ", "news");
        _rows.Add(row);
        var service = CreateService();

        Assert.False((await service.Update(1, new MediaLibraryUpdateForm { Title = "  " })).Success);
        var result = await service.Update(1, new MediaLibraryUpdateForm { Title = " Ảnh mới ", Alt = "Mô tả" });

        Assert.True(result.Success, result.Error);
        Assert.Equal("Ảnh mới", row.Title);
        Assert.Equal("Mô tả", row.Alt);
        Assert.Equal("news", row.Source);
        Assert.Equal(ResultErrors.NotFound, (await service.Update(99, new MediaLibraryUpdateForm { Title = "x" })).Error);
    }
}
