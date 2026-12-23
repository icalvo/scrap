using System.Diagnostics.CodeAnalysis;
using Scrap.Application.VisitedPages;

namespace Scrap.CommandLine.Commands;

[SuppressMessage("ReSharper", "ClassNeverInstantiated.Global")]
internal sealed class MarkVisitedVerb(IVisitedPagesApplicationService visitedPagesApplicationService)
    : IVerb<MarkVisitedVerb, MarkVisitedOptions>
{
    public async Task ExecuteAsync(MarkVisitedOptions options)
    {
        var urlLines = options.Urls ?? ConsoleTools.ConsoleInput();
        foreach (var urlLine in urlLines)
        {
            var pageUrl = new Uri(urlLine);
            await visitedPagesApplicationService.MarkVisitedPageAsync(pageUrl);
            Console.WriteLine($"Visited {pageUrl}");
        }
    }
}
