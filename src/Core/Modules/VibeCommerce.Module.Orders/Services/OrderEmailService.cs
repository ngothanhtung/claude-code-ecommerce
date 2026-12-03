using System.Collections.Generic;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Templates;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Templates;

namespace VibeCommerce.Module.Orders.Services;

public class OrderEmailService(IEmailSender emailSender, ITemplateRenderer templateRenderer) : IOrderEmailService
{
    private readonly IEmailSender _emailSender = emailSender;
    private readonly ITemplateRenderer _templateRenderer = templateRenderer;

    public async Task SendEmailToUser(User user, Order order)
    {
        var emailBody = await _templateRenderer.RenderAsync<OrderEmailToCustomer>(new Dictionary<string, object> { [nameof(OrderEmailToCustomer.Order)] = order });
        var emailSubject = $"Order information #{order.Id}";
        await _emailSender.SendEmailAsync(user.Email, emailSubject, emailBody, true);
    }
}
