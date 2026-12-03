using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Search.BackOffice.ViewModels;
using VibeCommerce.Module.Search.Models;

namespace VibeCommerce.Module.Search.BackOffice.Services;

public interface ISearchReportService
{
    /// <summary>The keywords shoppers searched most, most searched first.</summary>
    Task<IList<SearchKeywordCount>> GetMostSearchedKeywords(int count = 5);
}

public class SearchReportService(IRepository<Query> queryRepository) : ISearchReportService
{
    private readonly IRepository<Query> _queryRepository = queryRepository;

    public async Task<IList<SearchKeywordCount>> GetMostSearchedKeywords(int count = 5) =>
        await _queryRepository.Query()
            .GroupBy(x => x.QueryText)
            .OrderByDescending(g => g.Count())
            .Select(g => new SearchKeywordCount(g.Key, g.Count()))
            .Take(count)
            .ToListAsync();
}
