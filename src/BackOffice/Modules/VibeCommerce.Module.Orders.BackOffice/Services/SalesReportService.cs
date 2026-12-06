using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Orders.BackOffice.ViewModels;
using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Orders.BackOffice.Services;

/// <summary>
/// Sales figures for the back-office dashboard: daily revenue for the chart, period KPIs and order counts by
/// status. Days are store-local (Global.TimeZoneId). Admins see top-level orders (a multi-vendor order counts
/// once); vendors see their own orders.
/// </summary>
public interface ISalesReportService
{
    Task<SalesReport> GetSales();
}

public class SalesReportService(IRepository<Order> orderRepository, IBackOfficeContext backOffice) : ISalesReportService
{
    /// <summary>Days covered by the chart; KPIs compare the last <see cref="PeriodDays"/> days with the ones before.</summary>
    public const int ChartDays = 90;
    public const int PeriodDays = 30;

    /// <summary>Orders that never turn into revenue.</summary>
    private static readonly OrderStatus[] Lost = [OrderStatus.Canceled, OrderStatus.Refunded, OrderStatus.PaymentFailed];

    /// <summary>Orders handed to the customer.</summary>
    private static readonly OrderStatus[] Fulfilled = [OrderStatus.Shipped, OrderStatus.Complete, OrderStatus.Closed];

    private readonly IRepository<Order> _orderRepository = orderRepository;
    private readonly IBackOfficeContext _backOffice = backOffice;

    public async Task<SalesReport> GetSales()
    {
        // Same scope as the order list (api/orders/grid): status counts match its rows.
        var visible = _orderRepository.Query();
        if (!_backOffice.IsStoreWide)
        {
            var vendorId = await _backOffice.GetVendorScope();
            visible = visible.Where(x => x.VendorId == vendorId);
        }

        // Revenue counts a multi-vendor order once: admins sum top-level orders, vendors their own.
        var query = _backOffice.IsStoreWide ? visible.Where(x => x.ParentId == null) : visible;

        var today = DateTimeOffset.UtcNow.ToStoreTime().Date;
        var firstDay = today.AddDays(-(ChartDays - 1));
        var from = StartOfStoreDay(firstDay);

        var orders = (await query
                .Where(x => x.CreatedOn >= from && !Lost.Contains(x.OrderStatus))
                .Select(x => new { x.CreatedOn, x.OrderTotal, x.OrderStatus, x.CustomerId })
                .ToListAsync())
            .Select(x => new { Day = x.CreatedOn.ToStoreTime().Date, x.OrderTotal, x.OrderStatus, x.CustomerId })
            .ToList();

        var byDay = orders.ToLookup(x => x.Day);
        var days = Enumerable.Range(0, ChartDays)
            .Select(i => firstDay.AddDays(i))
            .Select(day => new SalesDay(
                day.ToString("yyyy-MM-dd"),
                byDay[day].Where(x => Fulfilled.Contains(x.OrderStatus)).Sum(x => x.OrderTotal),
                byDay[day].Where(x => !Fulfilled.Contains(x.OrderStatus)).Sum(x => x.OrderTotal),
                byDay[day].Count()))
            .ToList();

        var currentStart = today.AddDays(-(PeriodDays - 1));
        var previousStart = currentStart.AddDays(-PeriodDays);
        var current = orders.Where(x => x.Day >= currentStart).ToList();
        var previous = orders.Where(x => x.Day >= previousStart && x.Day < currentStart).ToList();

        static decimal Average(IReadOnlyCollection<decimal> totals) => totals.Count == 0 ? 0 : Math.Round(totals.Sum() / totals.Count, 2);

        var statusCounts = (await visible.GroupBy(x => x.OrderStatus).Select(g => new { g.Key, Count = g.Count() }).ToListAsync())
            .ToDictionary(x => x.Key.ToString(), x => x.Count);

        return new SalesReport(
            today.ToString("yyyy-MM-dd"),
            PeriodDays,
            days,
            new Kpi(current.Sum(x => x.OrderTotal), previous.Sum(x => x.OrderTotal)),
            new Kpi(current.Count, previous.Count),
            new Kpi(current.Select(x => x.CustomerId).Distinct().Count(), previous.Select(x => x.CustomerId).Distinct().Count()),
            new Kpi(Average([.. current.Select(x => x.OrderTotal)]), Average([.. previous.Select(x => x.OrderTotal)])),
            statusCounts);
    }

    /// <summary>The UTC instant a store-local day starts.</summary>
    private static DateTimeOffset StartOfStoreDay(DateTime storeDate)
    {
        var local = DateTime.SpecifyKind(storeDate.Date, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, StoreTime.Zone.GetUtcOffset(local)).ToUniversalTime();
    }
}
