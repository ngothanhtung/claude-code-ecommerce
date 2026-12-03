using System.Threading.Tasks;
using Moq;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Cms.BackOffice.Services;
using VibeCommerce.Module.Cms.BackOffice.ViewModels;
using VibeCommerce.Module.Cms.Models;
using Xunit;

namespace VibeCommerce.Module.Cms.Tests.Services;

public class MenuAdminServiceTests
{
    [Fact]
    public async Task Create_AddsAndReturnsTheMenu()
    {
        var menus = new Mock<IRepository<Menu>>();
        Menu added = null;
        menus.Setup(x => x.Add(It.IsAny<Menu>())).Callback<Menu>(x => added = x);
        var service = new MenuAdminService(menus.Object, Mock.Of<IRepository<MenuItem>>());

        var created = await service.Create(new MenuForm { Name = "NewMenu", IsPublished = true });

        menus.Verify(x => x.SaveChangesAsync(), Times.Once);
        Assert.Equal("NewMenu", added.Name);
        Assert.Equal("NewMenu", created.Name);
        Assert.True(created.IsPublished);
        Assert.False(created.IsSystem);
    }
}
