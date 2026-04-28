# Wechat Crawler (Playwright + C#)

一个可运行的 .NET 8 采集骨架，包含：

- Playwright 采集器
- 随机延迟限速器
- Polly 重试策略
- 后台 Worker 作业调度入口
- 仓储层接口（默认 InMemory）

## 运行步骤

1. 安装 .NET 8 SDK
2. 安装 Playwright 浏览器：
   ```bash
   pwsh bin/Debug/net8.0/playwright.ps1 install
   ```
3. 运行：
   ```bash
   dotnet run --project src/WechatCrawler/WechatCrawler.csproj
   ```

> 请仅采集你有权限/授权的数据。
