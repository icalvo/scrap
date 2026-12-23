using Scrap.Common;
using Scrap.Domain.Jobs;

namespace Scrap.Application.Scrap.One;

public class ScrapOneApplicationService(IJobBuilder jobBuilder, ISingleScrapService singleScrapService)
    : IScrapOneApplicationService
{
    public Task ScrapAsync(IScrapOneCommand oneCommand) =>
        jobBuilder.BuildJobAsync(
            oneCommand.NameOrRootUrl,
            oneCommand.FullScan,
            oneCommand.DownloadAlways,
            oneCommand.DisableMarkingVisited,
            oneCommand.DisableResourceWrites).DoAsync(x => singleScrapService.ExecuteJobAsync(x.siteName, x.job));
}
