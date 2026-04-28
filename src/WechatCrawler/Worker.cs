using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WechatCrawler.Jobs;

namespace WechatCrawler;

public sealed class Worker(CrawlJob crawlJob, ILogger<Worker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // TODO: 替换为你自有/授权的 URL 来源（DB/队列/API）
        var urls = new[]
        {
            "https://mp.weixin.qq.com/s/example-authorized-article-1",
            "https://mp.weixin.qq.com/s/example-authorized-article-2"
        };

        logger.LogInformation("Crawl worker started, url count: {Count}", urls.Length);
        await crawlJob.RunAsync(urls, stoppingToken);
        logger.LogInformation("Crawl worker finished.");
    }
}
