using System.Collections.Generic;
using System.Threading.Tasks;
using VibeCommerce.Module.SampleData.ViewModels;

namespace VibeCommerce.Module.SampleData.Services
{
    public interface ISampleDataService
    {
        IList<string> GetAvailableIndustries();

        Task ResetToSampleData(SampleDataOption model);
    }
}
