using System.Diagnostics.CodeAnalysis;
using Scrap.Application.Traversal;
using Scrap.Common;

namespace Scrap.CommandLine.Commands;

[SuppressMessage("ReSharper", "ClassNeverInstantiated.Global")]
internal sealed class TraverseVerb(ITraversalApplicationService traversalApplicationService)
    : IVerb<TraverseVerb, TraverseOptions>
{
    public Task ExecuteAsync(TraverseOptions options) => traversalApplicationService.TraverseAsync(options).ForEachAsync(x => Console.WriteLine(x));
}
