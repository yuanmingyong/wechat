namespace WechatCrawler.App;

public sealed class CrawlerOptions
{
    public const string SectionName = "Crawler";

    public string UserAgent { get; init; } = string.Empty;
    public string Locale { get; init; } = "zh-CN";
    public string TimezoneId { get; init; } = "Asia/Shanghai";
    public int NavigationTimeoutSeconds { get; init; } = 60;
    public int SelectorTimeoutSeconds { get; init; } = 20;
    public int MinDelayMilliseconds { get; init; } = 1200;
    public int MaxDelayMilliseconds { get; init; } = 4500;
    public int MaxRetryAttempts { get; init; } = 3;
}
