using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure.Templates;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Inventory.Templates;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Inventory.Models;

namespace VibeCommerce.Module.Inventory.Services
{
    public class StockSubscriptionService : IStockSubscriptionService
    {
        private readonly IRepository<ProductBackInStockSubscription> _productBackInStockSubscriptionRepository;
        private readonly IRepository<Product> _productRepository;
        private readonly IEmailSender _emailSender;
        private readonly ITemplateRenderer _templateRenderer;
        private readonly IMediaService _mediaService;
        private readonly ICurrencyService _currencyService;
        private readonly IWorkContext _workContext;
        private readonly IConfiguration _configuration;

        public StockSubscriptionService(IRepository<ProductBackInStockSubscription> backInStockSubscriptionRepository, IEmailSender emailSender, ITemplateRenderer templateRenderer, IRepository<Product> productRepository,
            IMediaService mediaService, ICurrencyService currencyService, IWorkContext workContext, IConfiguration configuration)
        {
            _productBackInStockSubscriptionRepository = backInStockSubscriptionRepository;
            _emailSender = emailSender;
            _templateRenderer = templateRenderer;
            _mediaService = mediaService;
            _currencyService = currencyService;
            _workContext = workContext;
            _configuration = configuration;
            _productRepository = productRepository;
        }

        public async Task ProductBackInStockSendNotificationsAsync(long productId)
        {
            var subscriptions = await _productBackInStockSubscriptionRepository
                .Query()
                .Where(o => o.ProductId == productId)
                .ToListAsync();

            var product = await _productRepository
                .Query()
                .Where(o => o.Id == productId)
                .Include(o => o.ThumbnailImage)
                .FirstOrDefaultAsync();

            // Links must point to the storefront even when stock is updated from the back office.
            var storefrontUrl = (_configuration["FrontStore:BaseUrl"] ?? "https://" + _workContext.GetCurrentHostName()).TrimEnd('/');
            var emailBody = await _templateRenderer.RenderAsync<ProductBackInStockEmail>(new Dictionary<string, object>
            {
                [nameof(ProductBackInStockEmail.Product)] = product,
                [nameof(ProductBackInStockEmail.ThumbnailUrl)] = product.ThumbnailImage == null ? null : storefrontUrl + _mediaService.GetThumbnailUrl(product.ThumbnailImage),
                [nameof(ProductBackInStockEmail.ProductUrl)] = $"{storefrontUrl}/{product.Slug}",
                [nameof(ProductBackInStockEmail.Price)] = _currencyService.FormatCurrency(product.Price)
            });
            var emailSubject = $"Back in stock";
            
            foreach (var subscription in subscriptions)
            {
                await _emailSender.SendEmailAsync(subscription.CustomerEmail, emailSubject, emailBody, true);
                
                _productBackInStockSubscriptionRepository.Remove(subscription);
            }

            await _productBackInStockSubscriptionRepository.SaveChangesAsync();
        }

        public async Task ProductBackInStockSubscribeAsync(long productId, string customerEmail)
        {
            var subscription = new ProductBackInStockSubscription
            {
                ProductId = productId,
                CustomerEmail = customerEmail
            };

            _productBackInStockSubscriptionRepository.Add(subscription);

            await _productBackInStockSubscriptionRepository.SaveChangesAsync();
        }
    }
}
