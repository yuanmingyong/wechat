using System.Collections.Concurrent;
using WechatCrawler.Models;

namespace WechatCrawler.Storage;

public sealed class InMemoryArticleRepository : IArticleRepository
{
    private readonly ConcurrentDictionary<string, ArticleRaw> _articles = new(StringComparer.OrdinalIgnoreCase);

    public Task SaveAsync(ArticleRaw article, CancellationToken cancellationToken = default)
    {
        var key = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(article.Url)));
        _articles[key] = article;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyCollection<ArticleRaw>> ListAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult((IReadOnlyCollection<ArticleRaw>)_articles.Values.ToArray());
    }
}
