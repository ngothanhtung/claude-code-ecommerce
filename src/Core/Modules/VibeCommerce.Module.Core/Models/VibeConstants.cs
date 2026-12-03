namespace VibeCommerce.Module.Core.Models;

public class VibeConstants
{
    public const string ThemeConfigKey = "Theme";

    /// <summary>
    /// One setting per theme the storefront has installed (<c>Theme.Installed.&lt;Name&gt;</c>, value = the theme's
    /// JSON); the storefront writes them at startup so the back office can list themes without loading them.
    /// </summary>
    public const string InstalledThemeKeyPrefix = "Theme.Installed.";
}
