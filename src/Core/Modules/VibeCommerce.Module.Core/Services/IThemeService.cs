using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using VibeCommerce.Module.Core.ViewModels;

namespace VibeCommerce.Module.Core.Services
{
    public interface IThemeService
    {
        Task<IList<ThemeListItem>> GetInstalledThemes();

        Task SetCurrentTheme(string themeName);

        string PackTheme(string themeName);

        Task Install(Stream stream, string themeName);

        void Delete(string themeName);

        string GetThumbnailPath(string themeName);
    }
}
