using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;
using Scrap.Common;
using Scrap.Common.Graphs;
using Scrap.Domain.Jobs;
using Scrap.Domain.Pages;
using Scrap.Domain.Resources;

namespace Scrap.Domain;

public class ScrapDownloadsService(
    IGraphSearch graphSearch,
    ILogger<ScrapDownloadsService> logger,
    IDownloadStreamProviderFactory downloadStreamProviderFactory,
    IResourceRepositoryFactory resourceRepositoryFactory,
    IPageRetrieverFactory pageRetrieverFactory,
    IVisitedPageRepositoryFactory visitedPageRepositoryFactory,
    ILinkCalculatorFactory linkCalculatorFactory) : IScrapDownloadsService
{
    private const int RetryCount = 5;

    public async Task DownloadLinksAsync(Job job)
    {
        var resourceRepository = await resourceRepositoryFactory.BuildAsync(job);
        var rootUri = job.RootUrl;
        var adjacencyXPath = job.AdjacencyXPath;
        job.ValidateResourceCapabilities();

        async Task Download((ResourceInfo info, Stream stream) x)
        {
            var (info, stream) = x;
            await resourceRepository.UpsertAsync(info, stream);
            logger.LogInformation("Downloading {Url}", info.ResourceUrl);
            var key = await resourceRepository.GetKeyAsync(info);
            logger.LogInformation("Downloaded to {Key}", key);
        }

        ValueTask<bool> IsNotDownloaded(ResourceInfo info) =>
            IsNotDownloadedAsync(info, resourceRepository, job.DownloadAlways);

        var downloadStreamProvider = downloadStreamProviderFactory.Build(job);

        Task ProcessPageAsync(IPage page, int pageIndex)
        {
            var privatePage = page;

            Task ProcessResourceAsync() =>
                ResourceLinks(privatePage, pageIndex, job.ResourceXPath).ToAsyncEnumerable()
                    .Where((info, _) => IsNotDownloaded(info))
                    .Select(
                        (Func<ResourceInfo, CancellationToken, ValueTask<(ResourceInfo x, Stream stream)>>)(
                            async (resourceLink, _) =>
                            (
                                x: resourceLink,
                                stream: await downloadStreamProvider.GetStreamAsync(resourceLink.ResourceUrl))))
                    .DoAwait(Download)
                    .ExecuteAsync();

            return new ResiliencePipelineBuilder()
                .AddRetry(
                    new RetryStrategyOptions
                    {
                        MaxRetryAttempts = RetryCount,
                        Delay = TimeSpan.Zero,
                        OnRetry = async args =>
                        {
                            logger.LogWarning(
                                "Error #{RetryCount} processing page resources: {Message}. Reloading page and trying again...",
                                args.AttemptNumber,
                                args.Outcome.Exception?.Message);
                            privatePage = await privatePage.ReloadAsync();
                        }
                    })
                .Build()
                .ExecuteAsync(async _ => await ProcessResourceAsync())
                .AsTask();
        }

        var pageRetriever = pageRetrieverFactory.Build(job);
        var linkCalculator = linkCalculatorFactory.Build(job);
        var visitedPageRepository = visitedPageRepositoryFactory.Build(job);

        var pipeline = Pages(rootUri, pageRetriever, adjacencyXPath, linkCalculator)
            .Do(page => logger.LogDebug("Processing page {PageUrl}", page.Uri))
            .DoAwait(ProcessPageAsync).DoAwait(page => visitedPageRepository.UpsertAsync(page.Uri));

        await pipeline.ExecuteAsync();
    }

    private static IEnumerable<ResourceInfo> ResourceLinks(
        IPage page,
        int crawlPageIndex,
        XPath resourceXPathExpression)
    {
        var links = page.Links(resourceXPathExpression).ToArray();
        return links.Select(
            (resourceUrl, resourceIndex) => new ResourceInfo(page, crawlPageIndex, resourceUrl, resourceIndex));
    }

    private IAsyncEnumerable<IPage> Pages(
        Uri rootUri,
        IPageRetriever pageRetriever,
        XPath? adjacencyXPath,
        ILinkCalculator linkCalculator) =>
        graphSearch.SearchAsync(
            rootUri,
            pageRetriever.GetPageAsync,
            page => linkCalculator.CalculateLinks(page, adjacencyXPath));

    private async ValueTask<bool> IsNotDownloadedAsync(
        ResourceInfo info,
        IResourceRepository resourceRepository,
        bool downloadAlways)
    {
        if (downloadAlways)
        {
            return true;
        }

        var exists = await resourceRepository.ExistsAsync(info);
        if (!exists)
        {
            return true;
        }

        var key = await resourceRepository.GetKeyAsync(info);
        logger.LogDebug("{Resource} already downloaded", key);

        return false;
    }
}
