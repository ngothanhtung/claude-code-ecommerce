using System.Collections.Generic;
using VibeCommerce.Infrastructure.Localization;
using VibeCommerce.Infrastructure.Modules;

namespace VibeCommerce.Infrastructure
{
    public static class GlobalConfiguration
    {
        public static IList<ModuleInfo> Modules { get; set; } = new List<ModuleInfo>();

        /// <summary>Enabled languages (t_vibecommerce_localization_cultures.IsEnabled), refreshed when languages change.</summary>
        public static IList<Culture> Cultures { get; set; } = new List<Culture>();

        /// <summary>
        /// Language of the UI string keys written in code (<c>Localizer["Add to cart"]</c>). Its rows in
        /// t_vibecommerce_localization_resources are the catalogue of every key; other languages hold translations.
        /// </summary>
        public const string SourceCulture = "en-US";

        /// <summary>
        /// The store's default language (setting Global.DefaultCultureUI): entity content (product names, pages…)
        /// is written in it, and it is the storefront language when the URL has no language prefix.
        /// Refreshed with <see cref="Cultures"/>.
        /// </summary>
        public static string DefaultCulture { get; set; } = "vi-VN";

        public static string WebRootPath { get; set; }

        public static string ContentRootPath { get; set; }

        /// <summary>
        /// Kind of the running host. Background jobs (IHostedService) are registered only when it is
        /// BackOffice, so that they do not run twice when both hosts are up.
        /// </summary>
        public static ModuleKind HostKind { get; set; } = ModuleKind.BackOffice;

        public static bool RunsBackgroundJobs => HostKind == ModuleKind.BackOffice;

        /// <summary>Folder holding uploaded media (served at /user-content by both hosts).</summary>
        public static string UserContentPath { get; set; }

        /// <summary>Content root of VibeCommerce.FrontStoreWeb (its Themes folder). Equals ContentRootPath in the storefront.</summary>
        public static string StorefrontContentRootPath { get; set; }

        /// <summary>Web root of VibeCommerce.FrontStoreWeb (its wwwroot/themes folder). Equals WebRootPath in the storefront.</summary>
        public static string StorefrontWebRootPath { get; set; }
    }
}
