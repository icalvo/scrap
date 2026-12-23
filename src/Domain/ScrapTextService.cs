using System.Text;
using Microsoft.Extensions.Logging;
using Scrap.Common;
using Scrap.Common.Graphs;
using Scrap.Domain.Jobs;
using Scrap.Domain.Pages;
using Scrap.Domain.Resources;

namespace Scrap.Domain;

public class ScrapTextService(
    IGraphSearch graphSearch,
    IResourceRepositoryFactory resourceRepositoryFactory,
    IPageRetrieverFactory pageRetrieverFactory,
    IVisitedPageRepositoryFactory visitedPageRepositoryFactory,
    ILinkCalculatorFactory linkCalculatorFactory,
    ILogger<ScrapTextService> logger) : IScrapTextService
{
    public async Task ScrapTextAsync(Job job)
    {
        if (job.ResourceType != ResourceType.Text)
        {
            throw new InvalidOperationException($"Invalid resource type (should be {nameof(ResourceType.Text)})");
        }

        var resourceRepository = await resourceRepositoryFactory.BuildAsync(job);
        var rootUri = job.RootUrl;
        var adjacencyXPath = job.AdjacencyXPath;
        job.ValidateResourceCapabilities();

        var resourceXPath = job.ResourceXPath
            ?? throw new InvalidOperationException("Resource XPath is required after ValidateResourceCapabilities.");

        IAsyncEnumerable<(ResourceInfo info, string text)> PageTexts(IPage page, int crawlPageIndex) =>
            page.Contents(resourceXPath).Where(text => text != null).Select(
                (text, textIndex) => (info: new ResourceInfo(page, crawlPageIndex, page.Uri, textIndex),
                    text: text ?? "")).ToAsyncEnumerable();

        logger.LogDebug("Defining pipeline...");
        var pageRetriever = pageRetrieverFactory.Build(job);
        var linkCalculator = linkCalculatorFactory.Build(job);
        var visitedPageRepository = visitedPageRepositoryFactory.Build(job);
        var pipeline =
            Pages(rootUri, pageRetriever, adjacencyXPath, linkCalculator)
            .DoAwait((page, pageIndex) =>
                PageTexts(page, pageIndex)
                .Where((x, _) => IsNotDownloadedAsync(x.info, resourceRepository, job.DownloadAlways))
                .Select(x => (x.info, stream: (Stream)new MemoryStream(Encoding.UTF8.GetBytes(x.text))))
                .DoAwait(y => resourceRepository.UpsertAsync(y.info, y.stream)).DoAwait(
                    async x => logger.LogInformation(
                        "Downloaded text from {Url} to {Key}",
                        x.info.ResourceUrl,
                        await resourceRepository.GetKeyAsync(x.info))).ExecuteAsync())
            .DoAwait(page => visitedPageRepository.UpsertAsync(page.Uri));

        await pipeline.ExecuteAsync();
        logger.LogInformation("Finished!");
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
