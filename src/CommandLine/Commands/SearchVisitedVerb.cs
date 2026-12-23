using System.Diagnostics.CodeAnalysis;
using Scrap.Application.VisitedPages;

namespace Scrap.CommandLine.Commands;

[SuppressMessage("ReSharper", "ClassNeverInstantiated.Global")]
internal sealed class SearchVisitedVerb(IVisitedPagesApplicationService visitedPagesApplicationService)
    : IVerb<SearchVisitedVerb, SearchVisitedOptions>
{
    public async Task ExecuteAsync(SearchVisitedOptions options)
    {
        var search = options.Search ?? ConsoleTools.ConsoleInput().First();
        var result = visitedPagesApplicationService.SearchAsync(search);
        await foreach (var uri in result)
        {
            Console.WriteLine(uri);
        }
    }
}
