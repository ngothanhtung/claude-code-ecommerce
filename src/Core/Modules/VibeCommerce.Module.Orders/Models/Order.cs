using System.Text.Json.Serialization;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Orders.Models;

public class Order : EntityBase
{
    public Order()
    {
        CreatedOn = DateTimeOffset.UtcNow;
        LatestUpdatedOn = DateTimeOffset.UtcNow;
        OrderStatus = OrderStatus.New;
        IsMasterOrder = false;
    }

    public long CustomerId { get; set; }

    [JsonIgnore] // To simplify the json stored in order history
    public User Customer { get; set; }

    public DateTimeOffset LatestUpdatedOn { get; set; }

    public long LatestUpdatedById { get; set; }

    [JsonIgnore]
    public User LatestUpdatedBy { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    public long CreatedById { get; set; }

    [JsonIgnore]
    public User CreatedBy { get; set; }

    public long? VendorId { get; set; }

    [StringLength(450)]
    public string CouponCode { get; set; }

    [StringLength(450)]
    public string CouponRuleName { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal SubTotal { get; set; }

    public decimal SubTotalWithDiscount { get; set; }

    public long ShippingAddressId { get; set; }

    public OrderAddress ShippingAddress { get; set; }

    public long BillingAddressId { get; set; }

    public OrderAddress BillingAddress { get; set; }

    public IList<OrderItem> OrderItems { get; set; } = [];

    public OrderStatus OrderStatus { get; set; }

    [StringLength(1000)]
    public string OrderNote { get; set; }

    public long? ParentId { get; set; }

    [JsonIgnore]
    public Order Parent { get; set; }

    public bool IsMasterOrder { get; set; }

    [StringLength(450)]
    public string ShippingMethod { get; set; }

    public decimal ShippingFeeAmount { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal OrderTotal { get; set; }

    [StringLength(450)]
    public string PaymentMethod { get; set; }

    public decimal PaymentFeeAmount { get; set; }

    /// <summary>Service charge of a restaurant bill (cash register); part of <see cref="OrderTotal"/>, not taxed or discounted.</summary>
    public decimal ServiceChargeAmount { get; set; }

    /// <summary>Reward points the order spent (top-level orders); their value is taken off <see cref="OrderTotal"/>.</summary>
    public int RedeemedRewardPoints { get; set; }

    public decimal RedeemedRewardPointsAmount { get; set; }

    /// <summary>Paid with gift cards (top-level orders, after the reward points); taken off <see cref="OrderTotal"/>. Per card: GiftCardUsage.</summary>
    public decimal GiftCardAmount { get; set; }

    /// <summary>The affiliate who referred the customer (their <c>User.AffiliateId</c> when the order was placed, if active).</summary>
    public long? AffiliateId { get; set; }

    public Affiliate Affiliate { get; set; }

    /// <summary>Where the order was placed (online by default; POS for cash register sales).</summary>
    public SalesChannel SalesChannel { get; set; } = SalesChannel.Online;

    /// <summary>
    /// Warehouse the order's stock must be held in and taken from (a cash register's warehouse). Null = the usual choice
    /// by warehouse priority.
    /// </summary>
    public long? StockWarehouseId { get; set; }

    public IList<Order> Children { get; protected set; } = [];

    public void AddOrderItem(OrderItem item)
    {
        item.Order = this;
        OrderItems.Add(item);
    }
}
