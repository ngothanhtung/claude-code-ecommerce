using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Services;
using VibeCommerce.Module.Pricing.Services;

namespace VibeCommerce.Module.Orders.Events;

/// <summary>
/// Gift cards follow the order: a top-level order creates one card per unit of its gift card lines (face value = unit
/// price with tax, before discounts; recipient and sender default to the buyer), activates them from the status in
/// setting GiftCards.ActivationOrderStatus (emailing the recipients of virtual cards when set), and canceled or refunded
/// it gives back what it spent with gift cards and deactivates the cards it bought (setting GiftCards.DeactivateOnCancel).
/// </summary>
public class OrderGiftCardHandler(IGiftCardService giftCards, IGiftCardEmailService giftCardEmails, IRepository<Order> orderRepository, IRepository<User> userRepository)
    : IDomainEventHandler<OrderCreated>, IDomainEventHandler<OrderChanged>
{
    private readonly IGiftCardService _giftCards = giftCards;
    private readonly IGiftCardEmailService _giftCardEmails = giftCardEmails;
    private readonly IRepository<Order> _orderRepository = orderRepository;
    private readonly IRepository<User> _userRepository = userRepository;

    public async Task Handle(OrderCreated domainEvent, CancellationToken cancellationToken)
    {
        var order = domainEvent.Order;
        if (order.ParentId != null || order.Parent != null || order.Id == 0)
        {
            return;
        }

        var lines = order.OrderItems.Where(x => x.Product?.IsGiftCard == true).ToList();
        if (lines.Count > 0)
        {
            var buyer = await _userRepository.Query().Where(x => x.Id == order.CustomerId).Select(x => new { x.FullName, x.Email }).FirstOrDefaultAsync(cancellationToken);
            await _giftCards.CreatePurchased(order.Id, lines.Select(x =>
            {
                var info = GiftCardInfo.Parse(x.GiftCardInfo) ?? new GiftCardInfo();
                info.SenderName ??= buyer?.FullName;
                info.SenderEmail ??= buyer?.Email;
                if (info.RecipientName == null && info.RecipientEmail == null)
                {
                    info.RecipientName = buyer?.FullName;
                    info.RecipientEmail = x.Product.GiftCardType == GiftCardType.Virtual ? buyer?.Email : null;
                }

                return new PurchasedGiftCards(x.Id, x.Product.GiftCardType, FaceValue(x), x.Quantity, info);
            }));
        }

        await Apply(order);
    }

    public async Task Handle(OrderChanged domainEvent, CancellationToken cancellationToken)
    {
        var order = domainEvent.Order ?? await _orderRepository.Query().FirstOrDefaultAsync(x => x.Id == domainEvent.OrderId, cancellationToken);
        if (order != null && order.ParentId == null && order.Id != 0)
        {
            await Apply(order);
        }
    }

    private async Task Apply(Order order)
    {
        var settings = _giftCards.Settings;
        if (order.OrderStatus is OrderStatus.Canceled or OrderStatus.Refunded)
        {
            await _giftCards.ReturnOrderUsage(order.Id);
            if (settings.DeactivateOnCancel)
            {
                await _giftCards.DeactivateForOrder(order.Id);
            }

            return;
        }

        if (settings.ActivationOrderStatus > 0 && OrderRewardPointsHandler.EarnsPoints(order.OrderStatus, settings.ActivationOrderStatus))
        {
            var activated = await _giftCards.ActivateForOrder(order.Id);
            if (settings.NotifyRecipientOnActivation)
            {
                foreach (var card in activated.Where(x => x.Type == GiftCardType.Virtual && !x.IsRecipientNotified && !string.IsNullOrEmpty(x.RecipientEmail)))
                {
                    await _giftCardEmails.NotifyRecipient(card);
                }
            }
        }
    }

    /// <summary>
    /// What one card is worth: what the shopper paid for one unit (price with tax, minus the sale savings and the
    /// product discounts of the line), so a discount on gift cards never mints more value than was paid.
    /// </summary>
    public static decimal FaceValue(OrderItem item) =>
        item.Quantity > 0
            ? Math.Max(0, decimal.Round((item.ProductPrice * item.Quantity + item.TaxAmount - item.DiscountAmount) / item.Quantity, 2))
            : 0;
}
