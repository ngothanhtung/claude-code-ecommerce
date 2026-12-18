using System.Collections.Generic;
using System.Threading.Tasks;
using Moq;
using VibeCommerce.Infrastructure.Templates;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Services;
using VibeCommerce.Module.Orders.Templates;
using Xunit;

namespace VibeCommerce.Module.Orders.Tests;

public class OrderEmailServiceTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task A_customer_without_an_email_gets_no_order_email(string email)
    {
        var sender = new Mock<IEmailSender>();
        var renderer = new Mock<ITemplateRenderer>();
        var service = new OrderEmailService(sender.Object, renderer.Object);

        await service.SendEmailToUser(new User { Email = email }, new Order());

        sender.Verify(x => x.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()), Times.Never);
        renderer.Verify(x => x.RenderAsync<OrderEmailToCustomer>(It.IsAny<IDictionary<string, object>>()), Times.Never);
    }

    [Fact]
    public async Task A_customer_with_an_email_gets_the_order_email()
    {
        var sender = new Mock<IEmailSender>();
        var renderer = new Mock<ITemplateRenderer>();
        renderer.Setup(x => x.RenderAsync<OrderEmailToCustomer>(It.IsAny<IDictionary<string, object>>())).ReturnsAsync("<p>ok</p>");
        var service = new OrderEmailService(sender.Object, renderer.Object);

        await service.SendEmailToUser(new User { Email = "a@example.com" }, new Order());

        sender.Verify(x => x.SendEmailAsync("a@example.com", It.IsAny<string>(), "<p>ok</p>", true), Times.Once);
    }
}
