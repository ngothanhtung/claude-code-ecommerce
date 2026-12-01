using System;
using System.Collections.Generic;
using System.Linq;

namespace VibeCommerce.Infrastructure.Localization
{
    /// <summary>
    /// Language prefixes of storefront URLs: the default language has none ("/rau-cu"), every other
    /// enabled language has its two-letter code ("/en/rau-cu"), or its full lower-case code when two
    /// enabled languages share the two letters ("/en-gb/…" next to "/en-us/…").
    /// </summary>
    public static class CulturePrefix
    {
        /// <summary>URL prefix (without slashes) for <paramref name="cultureId"/> among <paramref name="cultureIds"/>.</summary>
        public static string For(string cultureId, IEnumerable<string> cultureIds)
        {
            ArgumentException.ThrowIfNullOrEmpty(cultureId);
            var twoLetters = TwoLetters(cultureId);
            var sharing = cultureIds.Count(id => string.Equals(TwoLetters(id), twoLetters, StringComparison.OrdinalIgnoreCase));
            return sharing > 1 ? cultureId.ToLowerInvariant() : twoLetters;
        }

        /// <summary>The enabled language whose prefix (two-letter or full code, any case) is <paramref name="segment"/>.</summary>
        public static bool TryMatch(string segment, IReadOnlyCollection<string> cultureIds, out string cultureId)
        {
            cultureId = null;
            if (string.IsNullOrEmpty(segment) || segment.Length > 16)
            {
                return false;
            }

            cultureId = cultureIds.FirstOrDefault(id => string.Equals(For(id, cultureIds), segment, StringComparison.OrdinalIgnoreCase))
                ?? cultureIds.FirstOrDefault(id => string.Equals(id, segment, StringComparison.OrdinalIgnoreCase));
            return cultureId != null;
        }

        /// <summary>Path of the same page in another language: <paramref name="path"/> is the path without any prefix.</summary>
        public static string PathFor(string cultureId, string defaultCultureId, IReadOnlyCollection<string> cultureIds, string path)
        {
            path = string.IsNullOrEmpty(path) ? "/" : path;
            if (string.Equals(cultureId, defaultCultureId, StringComparison.OrdinalIgnoreCase))
            {
                return path;
            }

            var prefix = "/" + For(cultureId, cultureIds);
            return path == "/" ? prefix + "/" : prefix + path;
        }

        private static string TwoLetters(string cultureId)
        {
            var dash = cultureId.IndexOf('-');
            return (dash > 0 ? cultureId[..dash] : cultureId).ToLowerInvariant();
        }
    }
}
