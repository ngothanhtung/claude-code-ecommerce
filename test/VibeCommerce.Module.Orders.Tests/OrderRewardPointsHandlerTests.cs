using VibeCommerce.Module.Orders.Events;
using VibeCommerce.Module.Orders.Models;
using Xunit;

namespace VibeCommerce.Module.Orders.Tests;

public class OrderRewardPointsHandlerTests
{
    [Theory]
    [InlineData(OrderStatus.New, 70, false)]
    [InlineData(OrderStatus.Shipped, 70, false)]
    [InlineData(OrderStatus.Complete, 70, true)]
    [InlineData(OrderStatus.Closed, 70, true)]
    [InlineData(OrderStatus.PaymentReceived, 30, true)]
    [InlineData(OrderStatus.PaymentFailed, 30, false)]
    [InlineData(OrderStatus.Shipping, 30, true)]
    [InlineData(OrderStatus.Canceled, 30, false)]
    [InlineData(OrderStatus.Refunded, 30, false)]
    public void EarnsPoints_FromTheAwardedStatusOfAGoingOrder(OrderStatus status, int awardedStatus, bool expected)
        => Assert.Equal(expected, OrderRewardPointsHandler.EarnsPoints(status, awardedStatus));

    [Fact]
    public void AmountPaid_LeavesOutShippingAndThePaymentFee()
    {
        var order = new Order { OrderTotal = 500000, ShippingFeeAmount = 30000, PaymentFeeAmount = 5000 };

        Assert.Equal(465000, OrderRewardPointsHandler.AmountPaid(order));
    }
}

public class OrderGiftCardHandlerTests
{
    [Fact]
    public void FaceValue_IsWhatOneUnitCostAfterDiscounts()
    {
        var item = new OrderItem { ProductPrice = 200000, Quantity = 2, TaxAmount = 40000, DiscountAmount = 80000 };

        Assert.Equal(180000, OrderGiftCardHandler.FaceValue(item));
    }

    [Fact]
    public void FaceValue_IsNeverNegative()
    {
        var item = new OrderItem { ProductPrice = 1000, Quantity = 1, DiscountAmount = 5000 };

        Assert.Equal(0, OrderGiftCardHandler.FaceValue(item));
    }
}
