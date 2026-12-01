using System.Threading.Tasks;
using System.Collections.Generic;
using SimplCommerce.Infrastructure.Templates;
using SimplCommerce.Module.Core.Models;
using SimplCommerce.Module.Core.Services;
using SimplCommerce.Module.Orders.Models;
using SimplCommerce.Module.Orders.Templates;

namespace SimplCommerce.Module.Orders.Services
{
    public class OrderEmailService : IOrderEmailService
    {
        private readonly IEmailSender _emailSender;
        private readonly ITemplateRenderer _templateRenderer;

        public OrderEmailService(IEmailSender emailSender, ITemplateRenderer templateRenderer)
        {
            _emailSender = emailSender;
            _templateRenderer = templateRenderer;
        }

        public async Task SendEmailToUser(User user, Order order)
        {
            var emailBody = await _templateRenderer.RenderAsync<OrderEmailToCustomer>(new Dictionary<string, object> { [nameof(OrderEmailToCustomer.Order)] = order });
            var emailSubject = $"Order information #{order.Id}";
            await _emailSender.SendEmailAsync(user.Email, emailSubject, emailBody, true);
        }
    }
}
