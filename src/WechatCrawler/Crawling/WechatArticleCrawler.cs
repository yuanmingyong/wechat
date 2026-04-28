using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Playwright;
using Polly;
using WechatCrawler.App;
using WechatCrawler.Models;

namespace WechatCrawler.Crawling;

public sealed class WechatArticleCrawler(
    IOptions<CrawlerOptions> options,
    IRateLimiter rateLimiter,
    ILogger<WechatArticleCrawler> logger) : IWechatArticleCrawler
{
    private readonly CrawlerOptions _options = options.Value;

    public async Task<ArticleRaw?> FetchAsync(string url, CancellationToken cancellationToken = default)
    {
        var pipeline = new ResiliencePipelineBuilder<ArticleRaw?>()
            .AddRetry(new Polly.Retry.RetryStrategyOptions<ArticleRaw?>
            {
                MaxRetryAttempts = _options.MaxRetryAttempts,
                Delay = TimeSpan.FromSeconds(1),
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
                ShouldHandle = new PredicateBuilder<ArticleRaw?>()
                    .Handle<TimeoutException>()
                    .Handle<PlaywrightException>(),
                OnRetry = args =>
                {
                    logger.LogWarning("Retry {Attempt} for {Url}.", args.AttemptNumber + 1, url);
                    return ValueTask.CompletedTask;
                }
            })
            .Build();

        return pipeline.ExecuteAsync(async ct =>
        {
            await rateLimiter.WaitAsync(ct);

            using var playwright = await Playwright.CreateAsync();
            await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });

            var context = await browser.NewContextAsync(new BrowserNewContextOptions
            {
                UserAgent = _options.UserAgent,
                Locale = _options.Locale,
                TimezoneId = _options.TimezoneId,
                ViewportSize = new ViewportSize { Width = 1440, Height = 2200 }
            });

            var page = await context.NewPageAsync();
            var gotoResponse = await page.GotoAsync(url, new PageGotoOptions
            {
                WaitUntil = WaitUntilState.NetworkIdle,
                Timeout = _options.NavigationTimeoutSeconds * 1000
            });

            if (gotoResponse is null || !gotoResponse.Ok)
            {
                logger.LogWarning("Non-success response while crawling {Url}. Status: {Status}", url, gotoResponse?.Status);
                return null;
            }

            await page.WaitForSelectorAsync("#activity-name", new() { Timeout = _options.SelectorTimeoutSeconds * 1000 });
            await page.WaitForSelectorAsync("#js_content", new() { Timeout = _options.SelectorTimeoutSeconds * 1000 });

            var title = (await page.TextContentAsync("#activity-name"))?.Trim() ?? string.Empty;
            var author = (await page.TextContentAsync("#js_name"))?.Trim() ?? string.Empty;
            var contentHtml = await page.InnerHTMLAsync("#js_content");

            var imageUrls = await page.EvaluateAsync<string[]>(@"
                () => Array.from(document.querySelectorAll('#js_content img'))
                    .map(x => x.getAttribute('data-src') || x.getAttribute('src'))
                    .filter(Boolean)
            ");

            return new ArticleRaw
            {
                Url = url,
                Title = title,
                Author = author,
                ContentHtml = contentHtml,
                ImageUrls = imageUrls,
                HttpStatus = gotoResponse.Status,
                CrawledAt = DateTimeOffset.UtcNow
            };
        }, cancellationToken);
    }
}
