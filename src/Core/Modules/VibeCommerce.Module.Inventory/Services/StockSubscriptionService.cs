using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Templates;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Inventory.Templates;

namespace VibeCommerce.Module.Inventory.Services;

public class StockSubscriptionService(IRepository<ProductBackInStockSubscription> backInStockSubscriptionRepository, IEmailSender emailSender, ITemplateRenderer templateRenderer, IRepository<Product> productRepository,
    IMediaService mediaService, ICurrencyService currencyService, IWorkContext workContext, IConfiguration configuration) : IStockSubscriptionService
{
    private readonly IRepository<ProductBackInStockSubscription> _productBackInStockSubscriptionRepository = backInStockSubscriptionRepository;
    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IEmailSender _emailSender = emailSender;
    private readonly ITemplateRenderer _templateRenderer = templateRenderer;
    private readonly IMediaService _mediaService = mediaService;
    private readonly ICurrencyService _currencyService = currencyService;
    private readonly IWorkContext _workContext = workContext;
    private readonly IConfiguration _configuration = configuration;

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
