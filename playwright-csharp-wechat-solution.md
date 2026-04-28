# Playwright + C# 采集微信文章完整方案（合规版）

> 目标：在**合法合规**前提下，使用 C# + Playwright 对公众号文章进行结构化采集、入库、增量更新与失败重试。

---

## 1. 先说边界与风险（必须）

1. 仅采集你有权限访问或授权的数据（例如自有公众号、明确授权的公众号、公开可访问页面）。
2. 遵守目标站点服务条款、robots 约束与当地法律法规（含数据与隐私合规要求）。
3. 不要尝试绕过登录安全措施、验证码或反自动化机制；遇到限制应降低频率并停止抓取。
4. 对个人信息最小化采集、最小化存储，设置保留期限和删除策略。

---

## 2. 总体架构

建议采用“**采集层 + 解析层 + 存储层 + 调度层 + 监控层**”的分层：

- **采集层（Playwright）**：加载页面、等待渲染完成、获取 DOM/网络响应。
- **解析层（Parser）**：抽取标题、作者、发布时间、正文、图片、视频、原文链接等字段。
- **存储层（DB + 对象存储）**：元数据入 MySQL/PostgreSQL，图片/附件入 OSS/S3/MinIO（可选）。
- **调度层（Job Scheduler）**：Cron/Quartz.NET 定时任务，支持增量抓取与重试。
- **监控层（Observability）**：日志、指标、告警（失败率、耗时、封禁率、空结果率）。

---

## 3. 技术栈建议

- .NET 8
- Microsoft.Playwright
- Serilog（结构化日志）
- Dapper 或 EF Core
- Polly（重试、熔断、限流）
- Quartz.NET（定时任务）

目录示例：

```text
src/
  WechatCrawler/
    Program.cs
    AppSettings.cs
    Crawling/
      BrowserFactory.cs
      ArticleCollector.cs
      DetailParser.cs
      RateLimiter.cs
    Storage/
      ArticleRepository.cs
    Jobs/
      CrawlJob.cs
    Models/
      ArticleRaw.cs
      ArticleNormalized.cs
```

---

## 4. 关键流程设计

### 4.1 入口来源

优先级建议：
1. 你自有/授权账号可导出的文章 URL 列表（最稳）
2. 公开可访问文章链接池（手工、合作方、合法来源）

### 4.2 单篇文章采集流程

1. 创建 BrowserContext（带固定 UA、时区、语言、viewport）。
2. `page.GotoAsync(url, WaitUntil=NetworkIdle)`。
3. 显式等待关键节点（如 `#activity-name`、`#js_content`）。
4. 解析字段：
   - 标题：`#activity-name`
   - 作者：`#js_name`
   - 账号名：`#js_profile_qrcode > div > strong`（页面结构可能变）
   - 发布时间：页面脚本变量或时间节点
   - 正文 HTML：`#js_content`
5. 正文净化：去广告块、脚本、样式内联处理。
6. 提取媒体资源：`img[data-src]`、`video source`。
7. 生成标准化结构并落库。

### 4.3 增量更新

- 使用 `url_hash` 唯一键去重。
- 维护 `last_crawled_at`、`content_hash`。
- `content_hash` 变化才更新正文版本，保留版本历史（可选）。

---

## 5. 反脆弱策略（稳定性核心）

1. **限速**：每域名并发 1~3，随机 sleep（如 1.2~4.5 秒）。
2. **抖动重试**：指数退避 + jitter（Polly）。
3. **上下文隔离**：失败页面重建 context/browser，避免状态污染。
4. **选择器双通道**：主选择器失败时用备用选择器 + XPath。
5. **降级抓取**：DOM 失败时尝试读取网络响应中的 HTML 片段。
6. **可观测性**：记录 URL、状态码、耗时、失败原因、截图路径。

---

## 6. C# + Playwright 核心示例

```csharp
using Microsoft.Playwright;

public sealed class WechatArticleCrawler
{
    public async Task<ArticleRaw?> FetchAsync(string url, CancellationToken ct = default)
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true,
            Args = new[] { "--disable-blink-features=AutomationControlled" }
        });

        var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36",
            Locale = "zh-CN",
            TimezoneId = "Asia/Shanghai",
            ViewportSize = new ViewportSize { Width = 1440, Height = 2200 }
        });

        var page = await context.NewPageAsync();

        // 采集证据，便于排障
        page.Console += (_, msg) => Console.WriteLine($"[console] {msg.Text}");
        page.RequestFailed += (_, req) => Console.WriteLine($"[req-failed] {req.Url} {req.Failure}");

        var resp = await page.GotoAsync(url, new PageGotoOptions
        {
            WaitUntil = WaitUntilState.NetworkIdle,
            Timeout = 60_000
        });

        if (resp == null || !resp.Ok)
            return null;

        await page.WaitForSelectorAsync("#activity-name", new PageWaitForSelectorOptions { Timeout = 20_000 });
        await page.WaitForSelectorAsync("#js_content", new PageWaitForSelectorOptions { Timeout = 20_000 });

        string title = (await page.TextContentAsync("#activity-name"))?.Trim() ?? string.Empty;
        string author = (await page.TextContentAsync("#js_name"))?.Trim() ?? string.Empty;
        string contentHtml = await page.InnerHTMLAsync("#js_content");

        var imageUrls = await page.EvaluateAsync<string[]>(@"
            () => Array.from(document.querySelectorAll('#js_content img'))
                       .map(x => x.getAttribute('data-src') || x.getAttribute('src'))
                       .filter(Boolean)
        ");

        return new ArticleRaw
        {
            Url = url,
            Title = title,
            Author = author,
            ContentHtml = contentHtml,
            ImageUrls = imageUrls,
            HttpStatus = resp.Status
        };
    }
}

public sealed class ArticleRaw
{
    public string Url { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string ContentHtml { get; set; } = string.Empty;
    public string[] ImageUrls { get; set; } = Array.Empty<string>();
    public int HttpStatus { get; set; }
}
```

---

## 7. 数据库表设计（最小可用）

`wechat_articles`：

- `id` bigint pk
- `url` text
- `url_hash` char(64) unique
- `title` varchar(512)
- `author` varchar(128)
- `publish_time` datetime null
- `content_html` longtext
- `content_text` longtext
- `cover_url` text null
- `image_count` int
- `content_hash` char(64)
- `first_seen_at` datetime
- `last_crawled_at` datetime
- `status` varchar(32)
- `error_message` text null

`wechat_article_media`：

- `id` bigint pk
- `article_id` bigint
- `media_type` varchar(16)
- `origin_url` text
- `stored_url` text null
- `sort_no` int

---

## 8. 调度与重试建议

- 普通队列：首次抓取任务。
- 重试队列：失败任务（按错误类型设置重试上限）。
- 死信队列：超过最大重试次数，人工排查。

重试策略：
- `Timeout / 5xx`：重试 3~5 次。
- `4xx`：通常不重试或低次数重试。
- 选择器缺失：短重试 1~2 次后入人工队列。

---

## 9. 上线清单（Checklist）

1. 配置中心（UA、并发、超时、代理、重试参数）。
2. 采集日志脱敏（cookie/token 不落盘）。
3. 失败截图与页面快照保存（仅故障样本）。
4. 日报指标：抓取成功率、平均耗时、更新率、空文率。
5. 灰度发布：先小流量验证再全量。

---

## 10. 常见问题

1. **正文缺失**：等待节点不充分，或延迟渲染；增加 `WaitForFunction`。
2. **图片链接失效**：`data-src` 与 `src` 混用，需双字段兜底。
3. **偶发超时**：提高超时 + 降低并发 + 打开重试抖动。
4. **结构变化导致解析失败**：建立选择器版本管理与回归样例。

---

## 11. 你可以直接落地的最小版本（MVP）

- 第 1 周：单篇采集 + 入库 + 命令行运行。
- 第 2 周：任务队列 + 重试 + 日志指标。
- 第 3 周：增量更新 + 内容版本化 + 基础告警。

如果你愿意，我可以下一步给你一份**可直接运行的 .NET 8 控制台项目骨架**（含 `Program.cs`、配置文件、仓储层、Quartz 定时任务、Dockerfile）。
