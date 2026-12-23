using System.Diagnostics.CodeAnalysis;
using Scrap.Application.Scrap.All;

namespace Scrap.CommandLine.Commands;

[SuppressMessage("ReSharper", "ClassNeverInstantiated.Global")]
internal sealed class AllVerb(
    IGlobalConfigurationChecker checker,
    IScrapAllApplicationService scrapAllApplicationService) : IVerb<AllVerb, ScrapAllOptions>
{
    public async Task ExecuteAsync(ScrapAllOptions options)
    {
        await checker.EnsureGlobalConfigurationAsync();
        await scrapAllApplicationService.ScrapAllAsync(options);
    }
}
