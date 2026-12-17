using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Orders.Services;

/// <summary>Library images in staff notes of return requests.</summary>
public class OrdersMediaUsageProvider(IRepository<ReturnRequest> returnRequestRepository) : IMediaUsageProvider
{
    private readonly IRepository<ReturnRequest> _returnRequestRepository = returnRequestRepository;

    public async Task<IReadOnlyList<MediaUsage>> FindUsages(string fileName) =>
        await _returnRequestRepository.Query()
            .Where(x => x.StaffNotes.Contains(fileName))
            .Select(x => new MediaUsage("return", x.Id, x.CustomNumber ?? ("#" + x.Id), false))
            .ToListAsync();
}
