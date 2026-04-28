namespace WechatCrawler.Models;

public sealed class ArticleRaw
{
    public string Url { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Author { get; init; } = string.Empty;
    public string ContentHtml { get; init; } = string.Empty;
    public IReadOnlyList<string> ImageUrls { get; init; } = Array.Empty<string>();
    public int HttpStatus { get; init; }
    public DateTimeOffset CrawledAt { get; init; }
}
