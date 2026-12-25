using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using PuppeteerSharp;
using PuppeteerSharp.Media;
using System;
using System.IO;
using System.Threading.Tasks;

namespace InventoryDashboard.Services
{
    public class SnapshotService : ISnapshotService
    {
        private readonly ILogger<SnapshotService> _logger;
        private readonly string _dashboardBaseUrl;
        private readonly string _baseUrl;

        public SnapshotService(ILogger<SnapshotService> logger, IConfiguration config)
        {
            _logger = logger;
            _dashboardBaseUrl = config["ApplicationSettings:BaseUrl"] ?? config["SnapshotSettings:DashboardUrl"] ?? throw new ArgumentNullException(nameof(config), "Dashboard URL not configured.");
            _baseUrl = config["ApplicationSettings:BaseUrl"] ?? config["SnapshotSettings:DashboardUrl"] ?? throw new ArgumentNullException(nameof(config), "Base URL not configured.");

            try
            {
                new BrowserFetcher().DownloadAsync().Wait();
                _logger.LogInformation("Chromium browserFetcher download check completed.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to ensure Chromium is downloaded. Snapshot feature might fail if Chrome is missing.");
            }
        }

        public async Task<string> CaptureAndSaveDashboardSnapshotAsync(DateTime date)
        {
            string tempDir = Path.GetTempPath();
            string fileName = $"DashboardSnapshot_{date:yyyyMMdd_HHmmss}_{Guid.NewGuid().ToString().Substring(0, 4)}.png";
            string localPath = Path.Combine(tempDir, fileName);

            const int defaultWidth = 1920;
            const int defaultHeight = 1200;
            const string chartSelector = "#agingPieChart";
            const string snapshotAreaSelector = "#dashboardContentArea";

            const int navigationTimeoutMs = 120000;
            const int chartTimeoutMs = 45000;
            const int stabilizationDelayMs = 15000;

            string formattedDate = date.ToString("yyyy-MM-dd");
            string finalUrl = $"{_baseUrl.TrimEnd('/')}/Home/Index?date={formattedDate}&isSnapshot=true";

            try
            {
                _logger.LogInformation($"Attempting to capture dashboard snapshot from URL: {finalUrl}");

                await using var browser = await Puppeteer.LaunchAsync(new LaunchOptions
                {
                    Headless = true,
                    Args = new[]
                    {
                        "--no-sandbox",
                        "--disable-setuid-sandbox",
                        "--window-size=1920,1200",
                        "--disable-web-security",
                        "--disable-features=IsolateOrigins,site-per-process",
                        "--no-gpu",
                        "--disable-dev-shm-usage",
                        "--disable-gpu"
                    }
                });

                await using var page = await browser.NewPageAsync();
                await page.SetCacheEnabledAsync(false);
                await page.SetViewportAsync(new ViewPortOptions { Width = defaultWidth, Height = defaultHeight });

                await page.GoToAsync(finalUrl, new NavigationOptions
                {
                    Timeout = navigationTimeoutMs,
                    WaitUntil = new[] { WaitUntilNavigation.Load, WaitUntilNavigation.DOMContentLoaded, WaitUntilNavigation.Networkidle0 }
                });
                await Task.Delay(10000);
                _logger.LogInformation("Initial post-navigation delay complete (10s).");

                await page.EvaluateExpressionAsync(@"
                    (async () => {
                        // Penting: Pastikan Chart.js di-render dengan background putih
                        const charts = document.querySelectorAll('canvas');
                        charts.forEach(c => {
                            c.style.backgroundColor = 'white';
                            c.style.display = 'block';
                        });

                        // Gulir ke bawah dan kembali untuk memaksa render penuh
                        window.scrollTo(0, document.body.scrollHeight);
                        await new Promise(r => setTimeout(r, 1000));
                        window.scrollTo(0, 0);
                    })();
                ");
                _logger.LogInformation("Injected JavaScript: Forced rendering and scrolling complete.");

                try
                {
                    await page.WaitForSelectorAsync(chartSelector, new WaitForSelectorOptions { Timeout = chartTimeoutMs, Visible = true });
                    _logger.LogInformation($"Chart element found. Waiting for rendering stabilization ({stabilizationDelayMs / 1000}s delay)...");

                    await Task.Delay(stabilizationDelayMs);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, $"Chart element ({chartSelector}) timed out. Snapshot taken after max delay.");
                    await Task.Delay(8000);
                }
                _logger.LogInformation($"Waiting for snapshot area element: {snapshotAreaSelector}");
                var element = await page.WaitForSelectorAsync(snapshotAreaSelector, new WaitForSelectorOptions { Timeout = 10000 });

                if (element == null)
                {
                    _logger.LogError($"Snapshot area element '{snapshotAreaSelector}' not found. Falling back to full page.");

                    await page.ScreenshotAsync(localPath, new ScreenshotOptions { FullPage = true });
                }
                else
                {
                    _logger.LogInformation("Capturing partial dashboard snapshot...");

                    await element.ScreenshotAsync(localPath, new PuppeteerSharp.ElementScreenshotOptions
                    {
                        Type = ScreenshotType.Png,
                    });
                }

                _logger.LogInformation($"Dashboard snapshot successfully captured and saved at: {localPath}");
                return localPath;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Critical error capturing dashboard snapshot from URL: {finalUrl}.");
                if (System.IO.File.Exists(localPath))
                {
                    System.IO.File.Delete(localPath);
                }
                throw;
            }
        }
    }
}
