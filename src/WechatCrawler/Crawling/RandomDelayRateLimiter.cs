using Microsoft.Extensions.Options;
using WechatCrawler.App;

namespace WechatCrawler.Crawling;

public sealed class RandomDelayRateLimiter(IOptions<CrawlerOptions> options) : IRateLimiter
{
    private readonly CrawlerOptions _options = options.Value;

    public Task WaitAsync(CancellationToken cancellationToken)
    {
        var delay = Random.Shared.Next(_options.MinDelayMilliseconds, _options.MaxDelayMilliseconds + 1);
        return Task.Delay(delay, cancellationToken);
    }
}
