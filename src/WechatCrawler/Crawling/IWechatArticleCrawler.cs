using WechatCrawler.Models;

namespace WechatCrawler.Crawling;

public interface IWechatArticleCrawler
{
    Task<ArticleRaw?> FetchAsync(string url, CancellationToken cancellationToken = default);
}
