using System.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using SimplCommerce.Infrastructure;
using SimplCommerce.Module.SampleData.Data;
using SimplCommerce.Module.Core.Services;
using SimplCommerce.Module.SampleData.ViewModels;

namespace SimplCommerce.Module.SampleData.Services
{
    public class SampleDataService : ISampleDataService
    {
        private readonly ISqlRepository _sqlRepository;
        private readonly IMediaService _mediaService;

        public SampleDataService(ISqlRepository sqlRepository, IMediaService mediaService)
        {
            _sqlRepository = sqlRepository;
            _mediaService = mediaService;
        }

        /// <summary>Folder holding the sample data sets, copied next to the host's binaries.</summary>
        public static string SampleContentRoot => Path.Combine(AppContext.BaseDirectory, "SampleContent");

        public IList<string> GetAvailableIndustries()
        {
            if (!Directory.Exists(SampleContentRoot))
            {
                return new List<string>();
            }

            return Directory.GetDirectories(SampleContentRoot)
                .Where(d => File.Exists(Path.Combine(d, "ResetToSampleData_Postgres.sql")))
                .Select(Path.GetFileName)
                .OrderBy(x => x)
                .ToList();
        }

        public async Task ResetToSampleData(SampleDataOption model)
        {
            // Only bundled sets can be used, so the name can never point outside SampleContent.
            if (model == null || !GetAvailableIndustries().Contains(model.Industry))
            {
                throw new ArgumentException($"Unknown sample data set '{model?.Industry}'.", nameof(model));
            }

            var sampleContentFolder = Path.Combine(SampleContentRoot, model.Industry);
            var lines = File.ReadLines(Path.Combine(sampleContentFolder, "ResetToSampleData_Postgres.sql"));
            _sqlRepository.RunCommands(_sqlRepository.PostgresCommands(lines));

            await CopyImages(sampleContentFolder);
        }

        private async Task CopyImages(string sampleContentFolder)
        {
            var imageFolder = Path.Combine(sampleContentFolder, "Images");
            IEnumerable<string> files = Directory.GetFiles(imageFolder);
            foreach (var file in files)
            {
                using (var stream = File.Open(file, FileMode.Open, FileAccess.Read))
                {
                    await _mediaService.SaveMediaAsync(stream, Path.GetFileName(file));
                }
            }
        }
    }
}
