using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.AspNetCore.Razor.Hosting;
using Xunit;

namespace VibeCommerce.ArchitectureTests
{
    /// <summary>
    /// The storefront renders precompiled views only (no runtime Razor compilation): every .cshtml of the
    /// FrontStoreWeb host (Views/, Themes/**) and of the FrontStoreWeb modules must be compiled into its assembly.
    /// </summary>
    public class PrecompiledViewsTests
    {
        private static readonly string RepoRoot = FindRepoRoot();

        public static IEnumerable<object[]> ViewProjects()
        {
            yield return new object[] { "src/FrontStoreWeb/VibeCommerce.FrontStoreWeb", "VibeCommerce.FrontStoreWeb" };
            foreach (var dir in Directory.GetDirectories(Path.Combine(RepoRoot, "src", "FrontStoreWeb", "Modules"), "VibeCommerce.Module.*").OrderBy(x => x))
            {
                if (Directory.GetFiles(dir, "*.csproj").Length > 0)
                {
                    yield return new object[] { Path.GetRelativePath(RepoRoot, dir).Replace('\\', '/'), Path.GetFileName(dir) };
                }
            }
        }

        [Theory]
        [MemberData(nameof(ViewProjects))]
        public void Every_view_is_precompiled(string projectFolder, string assemblyName)
        {
            var root = Path.Combine(RepoRoot, projectFolder);
            var compiled = Assembly.Load(assemblyName).GetCustomAttributes<RazorCompiledItemAttribute>()
                .Select(a => a.Identifier)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var missing = Directory.EnumerateFiles(root, "*.cshtml", SearchOption.AllDirectories)
                .Select(f => "/" + Path.GetRelativePath(root, f).Replace('\\', '/'))
                .Where(path => !path.StartsWith("/bin/") && !path.StartsWith("/obj/"))
                .Where(path => !compiled.Contains(path))
                .ToList();

            Assert.Empty(missing);
        }

        [Fact]
        public void No_project_uses_runtime_razor_compilation()
        {
            var offenders = Directory.EnumerateFiles(Path.Combine(RepoRoot, "src"), "*.*", SearchOption.AllDirectories)
                .Where(f => f.EndsWith(".csproj") || f.EndsWith(".props") || f.EndsWith(".targets") || f.EndsWith(".cs"))
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
                .Where(f => File.ReadAllText(f).Contains("RuntimeCompilation"))
                .Select(f => Path.GetRelativePath(RepoRoot, f))
                .ToList();

            Assert.Empty(offenders);
        }

        private static string FindRepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "VibeCommerce.sln")))
            {
                dir = dir.Parent;
            }

            return dir?.FullName ?? throw new InvalidOperationException("Cannot find the repository root.");
        }
    }
}
