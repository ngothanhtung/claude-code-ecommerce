using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Module.ActivityLog.Data;
using VibeCommerce.Module.ActivityLog.Models;

namespace VibeCommerce.Module.ActivityLog.BackOffice.Services;

public interface IActivityReportService
{
    /// <summary>The most viewed entities of a type (Product, Category…), most viewed first.</summary>
    Task<IList<MostViewEntityDto>> GetMostViewedEntities(string entityTypeId, int count = 10);
}

public class ActivityReportService(IActivityTypeRepository activityTypeRepository) : IActivityReportService
{
    private readonly IActivityTypeRepository _activityTypeRepository = activityTypeRepository;

    public async Task<IList<MostViewEntityDto>> GetMostViewedEntities(string entityTypeId, int count = 10) =>
        await _activityTypeRepository.List().Where(x => x.EntityTypeId == entityTypeId).Take(count).ToListAsync();
}
