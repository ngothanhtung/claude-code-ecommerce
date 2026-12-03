using System;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Pricing.Models;

namespace VibeCommerce.Module.Pricing.BackOffice.Controllers
{
    [Area("Pricing")]
    [Authorize(Roles = "admin")]
    [Route("api/cart-rule-usages")]
    public class CartRuleUsageApiController : Controller
    {
        private readonly IRepository<CartRuleUsage> _cartRuleUsageRepository;

        public CartRuleUsageApiController(IRepository<CartRuleUsage> cartRuleUsageRepository)
        {
            _cartRuleUsageRepository = cartRuleUsageRepository;
        }

        [HttpPost("grid")]
        public IActionResult List([FromBody] SmartTableParam param)
        {
            IQueryable<CartRuleUsage> query = _cartRuleUsageRepository
                .Query();

            {
                var search = param.ReadFilter<CartRuleUsageGridSearch>();
                if (!string.IsNullOrWhiteSpace(search.RuleName))
                {
                    query = query.WhereContainsText(x => x.CartRule.Name, search.RuleName);
                }

                if (!string.IsNullOrWhiteSpace(search.CouponCode))
                {
                    query = query.WhereContainsText(x => x.Coupon.Code, search.CouponCode);
                }

                if (!string.IsNullOrWhiteSpace(search.FullName))
                {
                    query = query.WhereContainsText(x => x.User.FullName, search.FullName);
                }

                if (search.CreatedOn?.Before is { } before)
                {
                    query = query.Where(x => x.CreatedOn <= before);
                }

                if (search.CreatedOn?.After is { } after)
                {
                    query = query.Where(x => x.CreatedOn >= after);
                }
            }

            var cartRuleUsages = query.ToSmartTableResult(
                param,
                x => new
                {
                    x.Id,
                    x.CartRuleId,
                    CartRuleName = x.CartRule.Name,
                    x.UserId,
                    x.User.FullName,
                    CouponCode = x.Coupon.Code,
                    x.OrderId,
                    x.CreatedOn
                });

            return Json(cartRuleUsages);
        }

        /// <summary>Filter values of the grid (search.predicateObject).</summary>
        public sealed class CartRuleUsageGridSearch
        {
            public string RuleName { get; set; }

            public string CouponCode { get; set; }

            public string FullName { get; set; }

            public GridDateRange CreatedOn { get; set; }
        }
    }
}
