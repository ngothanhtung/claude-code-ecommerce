using System;
using System.Collections.Generic;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.ViewModels;

namespace VibeCommerce.Module.Orders.FrontStoreWeb.ViewModels
{
    public class OrderHistoryListItem
    {
        private readonly ICurrencyService _currencyService;

        public OrderHistoryListItem(ICurrencyService currencyService)
        {
            _currencyService = currencyService;
        }

        public long Id { get; set; }

        public DateTimeOffset CreatedOn { get; set; }

        public decimal SubTotal { get; set; }

        public string SubTotalString { get { return _currencyService.FormatCurrency(SubTotal); } }

        public OrderStatus OrderStatus { get; set; }

        public IList<OrderHistoryProductVm> OrderItems { get; set; } = new List<OrderHistoryProductVm>();
    }
}
