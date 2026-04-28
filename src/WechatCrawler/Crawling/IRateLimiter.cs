namespace WechatCrawler.Crawling;

public interface IRateLimiter
{
    Task WaitAsync(CancellationToken cancellationToken);
}
