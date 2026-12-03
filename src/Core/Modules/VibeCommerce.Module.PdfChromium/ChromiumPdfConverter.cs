using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using PuppeteerSharp;
using PuppeteerSharp.Media;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.PdfChromium;

/// <summary>
/// HTML to PDF with headless Chromium (PuppeteerSharp): the same rendering as a browser's print, so templates use
/// modern CSS and <c>@page</c> rules. One browser per process, started on first use; each PDF uses its own tab.
/// Browser lookup: setting <c>Pdf:ChromiumPath</c>, then an installed Chromium/Chrome, then a copy downloaded to
/// <c>Pdf:DownloadPath</c> (default: the user's local app data).
/// </summary>
public sealed class ChromiumPdfConverter(IConfiguration configuration, ILogger<ChromiumPdfConverter> logger) : IPdfConverter, IAsyncDisposable
{
    private static readonly string[] KnownBrowsers =
    [
        "/usr/bin/chromium",
        "/usr/bin/chromium-browser",
        "/usr/bin/google-chrome",
        "/usr/bin/google-chrome-stable",
        "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome",
        "/Applications/Chromium.app/Contents/MacOS/Chromium",
        @"C:\Program Files\Google\Chrome\Application\chrome.exe",
        @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",
    ];

    private readonly SemaphoreSlim _launch = new(1, 1);
    private IBrowser _browser;

    public async Task<byte[]> ConvertAsync(string html, CancellationToken cancellationToken = default)
    {
        var browser = await GetBrowserAsync(cancellationToken);
        await using var page = await browser.NewPageAsync();
        // Templates are static HTML: no scripts, nothing to wait for but images and fonts.
        await page.SetJavaScriptEnabledAsync(false);
        await page.SetContentAsync(html, new NavigationOptions { WaitUntil = [WaitUntilNavigation.Load], Timeout = 30_000 });
        cancellationToken.ThrowIfCancellationRequested();
        return await page.PdfDataAsync(new PdfOptions
        {
            Format = PaperFormat.A4,
            PrintBackground = true,
            PreferCSSPageSize = true,
            MarginOptions = new MarginOptions { Top = "12mm", Bottom = "12mm", Left = "12mm", Right = "12mm" }
        });
    }

    private async Task<IBrowser> GetBrowserAsync(CancellationToken cancellationToken)
    {
        if (_browser is { IsClosed: false })
        {
            return _browser;
        }

        await _launch.WaitAsync(cancellationToken);
        try
        {
            if (_browser is { IsClosed: false })
            {
                return _browser;
            }

            var executable = await ResolveExecutableAsync();
            logger.LogInformation("Starting headless Chromium for PDFs: {Executable}", executable);
            _browser = await Puppeteer.LaunchAsync(new LaunchOptions
            {
                Headless = true,
                ExecutablePath = executable,
                // The Chromium sandbox needs user namespaces, often missing for service accounts on a VPS; the browser
                // only renders our own templates with JavaScript off. Set Pdf:Sandbox=true where the sandbox works.
                Args = configuration.GetValue("Pdf:Sandbox", false) ? ["--disable-dev-shm-usage"] : ["--no-sandbox", "--disable-dev-shm-usage"]
            });
            return _browser;
        }
        finally
        {
            _launch.Release();
        }
    }

    private async Task<string> ResolveExecutableAsync()
    {
        var configured = configuration["Pdf:ChromiumPath"];
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return File.Exists(configured) ? configured : throw new FileNotFoundException($"Pdf:ChromiumPath does not exist: {configured}");
        }

        var installed = KnownBrowsers.FirstOrDefault(File.Exists);
        if (installed != null)
        {
            return installed;
        }

        var downloadPath = configuration["Pdf:DownloadPath"];
        if (string.IsNullOrWhiteSpace(downloadPath))
        {
            downloadPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VibeCommerce", "chromium");
        }

        logger.LogWarning("No Chromium found ({Os}); downloading one to {Path}. Set Pdf:ChromiumPath to use an installed browser.", RuntimeInformation.OSDescription, downloadPath);
        var fetcher = new BrowserFetcher(new BrowserFetcherOptions { Path = downloadPath, Browser = SupportedBrowser.Chrome });
        var browser = await fetcher.DownloadAsync();
        return browser.GetExecutablePath();
    }

    public async ValueTask DisposeAsync()
    {
        if (_browser != null)
        {
            await _browser.DisposeAsync();
        }

        _launch.Dispose();
    }
}
