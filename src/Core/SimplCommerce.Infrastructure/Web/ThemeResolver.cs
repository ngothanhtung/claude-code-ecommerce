using System;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace SimplCommerce.Infrastructure.Web
{
    /// <summary>
    /// Decides which storefront theme a request uses. There is no un-themed ("Generic") storefront:
    /// a preview cookie or the <c>Theme</c> setting is used only when it names an installed theme folder,
    /// otherwise the store falls back to <see cref="DefaultTheme"/>.
    /// </summary>
    public static class ThemeResolver
    {
        public const string DefaultTheme = "GreenStore";

        private static readonly Regex ValidName = new Regex("^[A-Za-z0-9_-]+$", RegexOptions.Compiled);

        public static string GetCurrentTheme(HttpContext httpContext)
        {
            if (httpContext.Request.Cookies.TryGetValue("theme", out var previewingTheme) && IsInstalled(previewingTheme))
            {
                return previewingTheme;
            }

            var configuredTheme = httpContext.RequestServices.GetService<IConfiguration>()?["Theme"];
            return IsInstalled(configuredTheme) ? configuredTheme : DefaultTheme;
        }

        public static bool IsInstalled(string themeName)
        {
            if (string.IsNullOrWhiteSpace(themeName) || !ValidName.IsMatch(themeName))
            {
                return false;
            }

            // Before the host has set the content root (unit tests), trust the name.
            var root = ThemesRootPath;
            if (string.IsNullOrEmpty(root))
            {
                return true;
            }

            return Directory.Exists(Path.Combine(root, themeName));
        }

        /// <summary>
        /// Themes/ folder of the storefront. The back office manages themes too, so it points at the
        /// storefront's content root (FrontStore:ContentRootPath).
        /// </summary>
        public static string ThemesRootPath
        {
            get
            {
                var root = GlobalConfiguration.StorefrontContentRootPath ?? GlobalConfiguration.ContentRootPath;
                return string.IsNullOrEmpty(root) ? null : Path.Combine(root, "Themes");
            }
        }

        public static bool IsDefault(string themeName) =>
            string.Equals(themeName, DefaultTheme, StringComparison.OrdinalIgnoreCase);
    }
}
