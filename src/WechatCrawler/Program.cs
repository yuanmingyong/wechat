using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using WechatCrawler.App;
using WechatCrawler.Crawling;
using WechatCrawler.Jobs;
using WechatCrawler.Storage;

var host = Host.CreateDefaultBuilder(args)
    .UseSerilog((context, services, configuration) =>
    {
        configuration.ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services);
    })
    .ConfigureServices((context, services) =>
    {
        services.Configure<CrawlerOptions>(context.Configuration.GetSection(CrawlerOptions.SectionName));

        services.AddSingleton<IRateLimiter, RandomDelayRateLimiter>();
        services.AddSingleton<IArticleRepository, InMemoryArticleRepository>();
        services.AddSingleton<IWechatArticleCrawler, WechatArticleCrawler>();
        services.AddSingleton<CrawlJob>();
        services.AddHostedService<Worker>();
    })
    .Build();

await host.RunAsync();
