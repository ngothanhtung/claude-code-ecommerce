using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Orders.BackOffice.Controllers
{
    /// <summary>
    /// Sales figures for the back-office dashboard (shadcn dashboard-01): daily revenue for the chart, period KPIs
    /// and order counts by status. Days are store-local (Global.TimeZoneId). Admins see top-level orders (a
    /// multi-vendor order counts once); vendors see their own orders.
    /// </summary>
    [Area("Orders")]
    [Authorize(Roles = "admin, vendor")]
    [Route("api/dashboard")]
    [ApiController]
    public class DashboardApiController : ControllerBase
    {
        /// <summary>Days covered by the chart; KPIs compare the last <see cref="PeriodDays"/> days with the ones before.</summary>
        public const int ChartDays = 90;
        public const int PeriodDays = 30;

        /// <summary>Orders that never turn into revenue.</summary>
        private static readonly OrderStatus[] Lost = { OrderStatus.Canceled, OrderStatus.Refunded, OrderStatus.PaymentFailed };

        /// <summary>Orders handed to the customer.</summary>
        private static readonly OrderStatus[] Fulfilled = { OrderStatus.Shipped, OrderStatus.Complete, OrderStatus.Closed };

        private readonly IRepository<Order> _orderRepository;
        private readonly IWorkContext _workContext;

        public DashboardApiController(IRepository<Order> orderRepository, IWorkContext workContext)
        {
            _orderRepository = orderRepository;
            _workContext = workContext;
        }

        public sealed record DayVm(string Date, decimal Fulfilled, decimal Open, int Orders);

        public sealed record KpiVm(decimal Current, decimal Previous);

        public sealed record SalesVm(
            string Today,
            int PeriodDays,
            IList<DayVm> Days,
            KpiVm Revenue,
            KpiVm Orders,
            KpiVm Customers,
            KpiVm AverageOrder,
            IDictionary<string, int> StatusCounts);

        [HttpGet("sales")]
        public async Task<SalesVm> Sales()
        {
            // Same scope as the order list (api/orders/grid): status counts match its rows.
            var visible = _orderRepository.Query();
            if (!User.IsInRole("admin"))
            {
                var vendorId = (await _workContext.GetCurrentUser()).VendorId;
                visible = visible.Where(x => x.VendorId == vendorId);
            }

            // Revenue counts a multi-vendor order once: admins sum top-level orders, vendors their own.
            var query = User.IsInRole("admin") ? visible.Where(x => x.ParentId == null) : visible;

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
                .Select(day => new DayVm(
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

            return new SalesVm(
                today.ToString("yyyy-MM-dd"),
                PeriodDays,
                days,
                new KpiVm(current.Sum(x => x.OrderTotal), previous.Sum(x => x.OrderTotal)),
                new KpiVm(current.Count, previous.Count),
                new KpiVm(current.Select(x => x.CustomerId).Distinct().Count(), previous.Select(x => x.CustomerId).Distinct().Count()),
                new KpiVm(Average(current.Select(x => x.OrderTotal).ToList()), Average(previous.Select(x => x.OrderTotal).ToList())),
                statusCounts);
        }

        /// <summary>The UTC instant a store-local day starts.</summary>
        private static DateTimeOffset StartOfStoreDay(DateTime storeDate)
        {
            var local = DateTime.SpecifyKind(storeDate.Date, DateTimeKind.Unspecified);
            return new DateTimeOffset(local, StoreTime.Zone.GetUtcOffset(local)).ToUniversalTime();
        }
    }
}
