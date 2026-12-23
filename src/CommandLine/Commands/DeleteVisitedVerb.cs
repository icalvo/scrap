using System.Diagnostics.CodeAnalysis;
using Scrap.Application.VisitedPages;

namespace Scrap.CommandLine.Commands;

[SuppressMessage("ReSharper", "ClassNeverInstantiated.Global")]
internal sealed class DeleteVisitedVerb(IVisitedPagesApplicationService visitedPagesApplicationService)
    : IVerb<DeleteVisitedVerb, DeleteVisitedOptions>
{
    public async Task ExecuteAsync(DeleteVisitedOptions options)
    {
        var search = options.Search ?? ConsoleTools.ConsoleInput().First();
        var result = visitedPagesApplicationService.SearchAsync(search);
        await foreach (var uri in result)
        {
            Console.WriteLine(uri);
        }

        Console.WriteLine();
        Console.WriteLine("Deleting...");
        await visitedPagesApplicationService.DeleteAsync(search);
        Console.WriteLine("Finished!");
    }
}
