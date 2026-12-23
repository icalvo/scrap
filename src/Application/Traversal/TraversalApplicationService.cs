using Scrap.Common;
using Scrap.Common.Graphs;
using Scrap.Domain;
using Scrap.Domain.Jobs;
using Scrap.Domain.Pages;

namespace Scrap.Application.Traversal;

public class TraversalApplicationService(
    IGraphSearch graphSearch,
    IPageRetrieverFactory pageRetrieverFactory,
    ILinkCalculatorFactory linkCalculatorFactory,
    IJobBuilder jobBuilder) : ITraversalApplicationService
{
    public IAsyncEnumerable<string> TraverseAsync(ITraverseCommand command) =>
        jobBuilder.BuildJobAsync(command.NameOrRootUrl, command.FullScan, false, true, true).MapAsync(
                x => PagesAsync(x.job));

    private async IAsyncEnumerable<string> PagesAsync(Job job)
    {
        var rootUri = job.RootUrl;
        var adjacencyXPath = job.AdjacencyXPath;
        var pageRetriever = pageRetrieverFactory.Build(job);
        var linkCalculator = linkCalculatorFactory.Build(job);
        await foreach (var uri in Pages(rootUri, pageRetriever, adjacencyXPath, linkCalculator)
                           .Select(x => x.Uri.AbsoluteUri))
        {
            yield return uri;
        }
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
}
