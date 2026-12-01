using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using VibeCommerce.Hosting;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Localization;
using VibeCommerce.Module.Localization;
using Xunit;

namespace VibeCommerce.ArchitectureTests
{
    public class LocalizationTests
    {
        private static readonly string RepoRoot = FindRepoRoot();

        [Fact]
        public void BundledVietnameseCoversEveryLiteralKeyInCode()
        {
            var vi = LocalizationSeed.LoadBundled()["vi-VN"];
            var key = new Regex(@"(?:Localizer|_localizer|\bL)\[\s*""((?:[^""\\]|\\.)*)""", RegexOptions.Compiled);
            var missing = new SortedSet<string>();
            foreach (var file in Directory.EnumerateFiles(Path.Combine(RepoRoot, "src"), "*.*", SearchOption.AllDirectories)
                         .Where(f => f.EndsWith(".cshtml") || f.EndsWith(".cs") || f.EndsWith(".razor"))
                         .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") && !f.Contains("node_modules")))
            {
                foreach (Match m in key.Matches(File.ReadAllText(file)))
                {
                    var k = m.Groups[1].Value.Replace("\\\"", "\"");
                    if (!vi.ContainsKey(k))
                    {
                        missing.Add($"{k}  ({Path.GetRelativePath(RepoRoot, file)})");
                    }
                }
            }

            Assert.True(missing.Count == 0, "UI strings without a vi-VN translation in Module.Localization/Resources/vi-VN.json:\n" + string.Join("\n", missing));
        }

        [Fact]
        public void BundledTranslationsKeepPlaceholders()
        {
            var placeholder = new Regex(@"\{\d+\}");
            foreach (var (culture, strings) in LocalizationSeed.LoadBundled())
            {
                foreach (var (k, v) in strings)
                {
                    var expected = placeholder.Matches(k).Select(m => m.Value).OrderBy(x => x);
                    var actual = placeholder.Matches(v).Select(m => m.Value).OrderBy(x => x);
                    Assert.True(expected.SequenceEqual(actual), $"{culture}: \"{k}\" -> \"{v}\" changes the {{n}} placeholders");
                }
            }
        }

        [Theory]
        [InlineData("en-US", new[] { "vi-VN", "en-US" }, "en")]
        [InlineData("en-US", new[] { "vi-VN", "en-US", "en-GB" }, "en-us")]
        [InlineData("fr-FR", new[] { "vi-VN", "fr-FR" }, "fr")]
        public void PrefixIsTwoLettersUnlessShared(string culture, string[] enabled, string expected)
        {
            Assert.Equal(expected, CulturePrefix.For(culture, enabled));
        }

        [Fact]
        public void PrefixMatchingAndPaths()
        {
            var enabled = new[] { "vi-VN", "en-US" };
            Assert.True(CulturePrefix.TryMatch("EN", enabled, out var c1));
            Assert.Equal("en-US", c1);
            Assert.True(CulturePrefix.TryMatch("en-us", enabled, out var c2));
            Assert.Equal("en-US", c2);
            Assert.False(CulturePrefix.TryMatch("rau-cu", enabled, out _));
            Assert.False(CulturePrefix.TryMatch("", enabled, out _));

            Assert.Equal("/rau-cu", CulturePrefix.PathFor("vi-VN", "vi-VN", enabled, "/rau-cu"));
            Assert.Equal("/en/rau-cu", CulturePrefix.PathFor("en-US", "vi-VN", enabled, "/rau-cu"));
            Assert.Equal("/en/", CulturePrefix.PathFor("en-US", "vi-VN", enabled, "/"));
        }

        [Fact]
        public void RuntimeFallsBackWhenTheDefaultIsDisabled()
        {
            var original = (GlobalConfiguration.Cultures, GlobalConfiguration.DefaultCulture);
            try
            {
                LocalizationRuntime.Apply(new List<Culture> { new("en-US") { Name = "English" }, new("vi-VN") { Name = "Tiếng Việt" } }, "vi-VN");
                Assert.Equal("vi-VN", GlobalConfiguration.DefaultCulture);
                Assert.Equal("vi-VN", GlobalConfiguration.Cultures[0].Id);

                LocalizationRuntime.Apply(new List<Culture> { new("en-US") { Name = "English" } }, "vi-VN");
                Assert.Equal("en-US", GlobalConfiguration.DefaultCulture);
            }
            finally
            {
                GlobalConfiguration.Cultures = original.Cultures;
                GlobalConfiguration.DefaultCulture = original.DefaultCulture;
            }
        }

        private static string FindRepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "VibeCommerce.sln")))
            {
                dir = dir.Parent;
            }

            return dir?.FullName ?? throw new InvalidOperationException("Repository root not found");
        }
    }
}
