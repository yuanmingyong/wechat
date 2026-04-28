using Microsoft.Extensions.Logging;
using WechatCrawler.Crawling;
using WechatCrawler.Storage;

namespace WechatCrawler.Jobs;

public sealed class CrawlJob(
    IWechatArticleCrawler crawler,
    IArticleRepository repository,
    ILogger<CrawlJob> logger)
{
    public async Task RunAsync(IEnumerable<string> urls, CancellationToken cancellationToken)
    {
        foreach (var url in urls)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var article = await crawler.FetchAsync(url, cancellationToken);
            if (article is null)
            {
                logger.LogWarning("Skip saving due to empty crawl result: {Url}", url);
                continue;
            }

            await repository.SaveAsync(article, cancellationToken);
            logger.LogInformation("Saved article: {Title} ({Url})", article.Title, article.Url);
        }
    }
}
