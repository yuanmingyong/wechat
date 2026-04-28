using WechatCrawler.Models;

namespace WechatCrawler.Storage;

public interface IArticleRepository
{
    Task SaveAsync(ArticleRaw article, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<ArticleRaw>> ListAsync(CancellationToken cancellationToken = default);
}
