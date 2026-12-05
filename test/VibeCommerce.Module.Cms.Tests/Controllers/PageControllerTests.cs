using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Moq;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Cms.FrontStoreWeb.Controllers;
using VibeCommerce.Module.Cms.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Cms.Models;
using VibeCommerce.Module.Cms.Services;
using VibeCommerce.Module.Cms.ViewModels;
using VibeCommerce.Module.Core.Services;
using Xunit;

namespace VibeCommerce.Module.Cms.Tests.Controllers;

public class PageControllerTests
{
    [Fact]
    public async System.Threading.Tasks.Task PageDetail_ShouldReturns_CorrectModelType()
    {
        var mock = new Mock<IRepository<Page>>();
        mock.Setup(x => x.Query()).Returns(new List<Page>() { new() { Name = "Page", IsPublished = true } }.AsQueryable());
        var categories = new Mock<IPageCategoryService>();
        categories.Setup(x => x.GetTrail(It.IsAny<long?>())).ReturnsAsync([]);
        var pageController = new PageController(mock.Object, categories.Object, new Mock<IContentLocalizationService>().Object);

        var result = await pageController.PageDetail(It.IsAny<long>()) as ViewResult;
        
        Assert.IsType<PageVm>(result?.ViewData.Model);
    }
}
