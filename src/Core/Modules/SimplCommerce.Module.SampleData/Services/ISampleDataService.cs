using System.Collections.Generic;
using System.Threading.Tasks;
using SimplCommerce.Module.SampleData.ViewModels;

namespace SimplCommerce.Module.SampleData.Services
{
    public interface ISampleDataService
    {
        IList<string> GetAvailableIndustries();

        Task ResetToSampleData(SampleDataOption model);
    }
}
