using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Inventory.BackOffice.ViewModels;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Inventory.Services;

namespace VibeCommerce.Module.Inventory.BackOffice.Controllers
{
    [Area("Inventory")]
    [Authorize(Roles = "admin, vendor")]
    [Route("api/stocks")]
    public class StockApiController : Controller
    {
        private readonly IRepository<Stock> _stockRepository;
        private readonly IStockService _stockService;
        private readonly IStockSubscriptionService _stockSubscriptionService;
        private readonly IWorkContext _workContext;
        private readonly IRepository<Warehouse> _warehouseRepository;
        private readonly IRepository<StockHistory> _stockHistoryRepository;
        private readonly IRepository<ProductBackInStockSubscription> _backInStockSubscriptionRepository;

        public StockApiController(IRepository<Stock> stockRepository, IStockService stockService, IWorkContext workContext, IRepository<Warehouse> warehouseRepository, IRepository<StockHistory> stockHistoryRepository, IRepository<ProductBackInStockSubscription> backInStockSubscriptionRepository, IStockSubscriptionService stockSubscriptionService)
        {
            _stockRepository = stockRepository;
            _stockService = stockService;
            _workContext = workContext;
            _warehouseRepository = warehouseRepository;
            _stockHistoryRepository = stockHistoryRepository;
            _backInStockSubscriptionRepository = backInStockSubscriptionRepository;
            _stockSubscriptionService = stockSubscriptionService;
        }

        [HttpPost("grid")]
        public async Task<IActionResult> List(long warehouseId, [FromBody] SmartTableParam param)
        {
            var currentUser = await _workContext.GetCurrentUser();
            var warehouse = _warehouseRepository.Query().FirstOrDefault(x => x.Id == warehouseId);
            if(warehouse == null)
            {
                return NotFound();
            }

            if (!User.IsInRole("admin") && warehouse.VendorId != currentUser.VendorId)
            {
                return BadRequest(new { error = "You don't have permission to manage this warehouse" });
            }

            var query = _stockRepository.Query().Where(x => x.WarehouseId == warehouseId && !x.Product.HasOptions && !x.Product.IsDeleted);
            var filter = param.ReadFilter<StockGridFilter>();
            if (!string.IsNullOrWhiteSpace(filter.ProductName))
            {
                query = query.WhereContainsText(x => x.Product.Name, filter.ProductName);
            }

            if (!string.IsNullOrWhiteSpace(filter.ProductSku))
            {
                query = query.WhereContainsText(x => x.Product.Sku, filter.ProductSku);
            }

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var byName = query.WhereContainsText(x => x.Product.Name, filter.Search).Select(x => x.Id);
                var bySku = query.WhereContainsText(x => x.Product.Sku, filter.Search).Select(x => x.Id);
                query = query.Where(x => byName.Contains(x.Id) || bySku.Contains(x.Id));
            }

            if (filter.Stock.Count > 0)
            {
                var inStock = filter.Stock.Contains("in");
                var outOfStock = filter.Stock.Contains("out");
                query = query.Where(x => (inStock && x.Quantity > 0) || (outOfStock && x.Quantity <= 0));
            }

            if (filter.Kind.Count > 0)
            {
                var variant = filter.Kind.Contains("variant");
                var simple = filter.Kind.Contains("simple");
                query = query.Where(x => (variant && !x.Product.IsVisibleIndividually) || (simple && x.Product.IsVisibleIndividually));
            }

            query = query.WhereInNumberRange(x => (decimal)x.Quantity, filter.Quantity);

            var products = query.ToSmartTableResult(
                param,
                x => new
                {
                    x.Id,
                    x.ProductId,
                    ProductName = x.Product.Name,
                    ProductSku = x.Product.Sku,
                    x.Quantity,
                    AdjustedQuantity = 0
                });

            return Ok(products);
        }

        [HttpPut]
        public async Task<IActionResult> Put(long warehouseId, [FromBody] IList<StockVm> stockVms)
        {
            var currentUser = await _workContext.GetCurrentUser();
            var warehouse = _warehouseRepository.Query().FirstOrDefault(x => x.Id == warehouseId);
            if (warehouse == null)
            {
                return NotFound();
            }

            if (!User.IsInRole("admin") && warehouse.VendorId != currentUser.VendorId)
            {
                return BadRequest(new { error = "You don't have permission to manage this warehouse" });
            }

            foreach(var item in stockVms)
            {
                if(item.AdjustedQuantity == 0)
                {
                    continue;
                }

                var stockUpdateRequest = new StockUpdateRequest
                {
                    WarehouseId = warehouseId,
                    ProductId = item.ProductId,
                    AdjustedQuantity = item.AdjustedQuantity,
                    Note = item.Note,
                    UserId = currentUser.Id
                };

                await _stockService.UpdateStock(stockUpdateRequest);
            }

            return Accepted();
        }

        /// <summary>Stock changes of one product in one warehouse, one page at a time (default: newest first).</summary>
        [HttpPost("history/grid")]
        public async Task<IActionResult> GetStockHistory(long warehouseId, long productId, [FromBody] SmartTableParam param)
        {
            var warehouse = _warehouseRepository.Query().FirstOrDefault(x => x.Id == warehouseId);
            if (warehouse == null)
            {
                return NotFound();
            }

            var currentUser = await _workContext.GetCurrentUser();
            if (!User.IsInRole("admin") && warehouse.VendorId != currentUser.VendorId)
            {
                return BadRequest(new { error = "You don't have permission to manage this warehouse" });
            }

            var query = _stockHistoryRepository.Query()
                .Where(x => x.WarehouseId == warehouseId && x.ProductId == productId);

            var stockHistory = query.ToSmartTableResult(
                param,
                x => new
                {
                    x.Id,
                    x.Product.Name,
                    x.CreatedOn,
                    x.CreatedBy.FullName,
                    x.AdjustedQuantity,
                    x.Note
                });

            return Ok(stockHistory);
        }
    }
}
