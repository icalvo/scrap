using System.Diagnostics.CodeAnalysis;
using Scrap.Application.Scrap.One;

namespace Scrap.CommandLine.Commands;

[SuppressMessage("ReSharper", "ClassNeverInstantiated.Global")]
internal sealed class ScrapVerb(IScrapOneApplicationService scrapOneApplicationService)
    : IVerb<ScrapVerb, ScrapOneOptions>
{
    public async Task ExecuteAsync(ScrapOneOptions oneOptions) =>
        await scrapOneApplicationService.ScrapAsync(oneOptions);
}
