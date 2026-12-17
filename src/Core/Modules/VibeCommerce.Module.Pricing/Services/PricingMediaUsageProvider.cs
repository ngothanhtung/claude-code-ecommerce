using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Pricing.Models;

namespace VibeCommerce.Module.Pricing.Services;

/// <summary>Library images in discount descriptions.</summary>
public class PricingMediaUsageProvider(IRepository<CartRule> cartRuleRepository) : IMediaUsageProvider
{
    private readonly IRepository<CartRule> _cartRuleRepository = cartRuleRepository;

    public async Task<IReadOnlyList<MediaUsage>> FindUsages(string fileName) =>
        await _cartRuleRepository.Query()
            .Where(x => x.Description.Contains(fileName))
            .Select(x => new MediaUsage("discount", x.Id, x.Name, false))
            .ToListAsync();
}
