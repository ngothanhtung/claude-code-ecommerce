using System.Globalization;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Core.FrontStoreApi.Controllers
{
    /// <summary>Store-wide settings a client needs before rendering: languages, currency, time zone.</summary>
    [Route(Prefix + "/store")]
    public class StoreInfoApiController : StoreApiControllerBase
    {
        private readonly ICurrencyService _currencyService;
        private readonly IConfiguration _configuration;

        public StoreInfoApiController(ICurrencyService currencyService, IConfiguration configuration)
        {
            _currencyService = currencyService;
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult Get()
        {
            var currencyCulture = _currencyService.CurrencyCulture;
            string currencyCode = null;
            try
            {
                currencyCode = new RegionInfo(currencyCulture.Name).ISOCurrencySymbol;
            }
            catch (System.ArgumentException)
            {
                // Neutral culture: no region, no currency code.
            }

            return Ok(new
            {
                DefaultCulture = GlobalConfiguration.DefaultCulture,
                Cultures = GlobalConfiguration.Cultures.Where(c => c.IsEnabled).Select(c => new { c.Id, c.Name }),
                Currency = new
                {
                    Culture = currencyCulture.Name,
                    Code = currencyCode,
                    DecimalPlaces = _configuration.GetValue("Global.CurrencyDecimalPlace", 0)
                },
                TimeZone = _configuration.GetValue<string>("Global.TimeZoneId") ?? StoreTime.DefaultTimeZoneId,
                StorefrontUrl = _configuration["FrontStore:BaseUrl"]
            });
        }
    }
}
