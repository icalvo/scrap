using Microsoft.Extensions.Logging;
using Scrap.Domain.Jobs;
using Scrap.Domain.Sites;

namespace Scrap.Application.Scrap.All;

public class ScrapAllApplicationService(
    IJobBuilder jobBuilder,
    ILogger<ScrapAllApplicationService> logger,
    ISingleScrapService singleScrapService,
    ISiteRepository siteRepository) : IScrapAllApplicationService
{
    public async Task ScrapAllAsync(IScrapAllCommand command)
    {
        var sites = await siteRepository.GetScrappableAsync().ToArrayAsync();
        if (!sites.Any())
        {
            logger.LogWarning("No site found, nothing will be done");
            return;
        }

        logger.LogInformation(
            "The following sites will be run: {Sites}",
            string.Join(", ", sites.Select(x => x.Name)));
        foreach (var site in sites)
        {
            var job = jobBuilder.BuildJob(
                site,
                null,
                null,
                command.FullScan,
                command.DownloadAlways,
                command.DisableMarkingVisited,
                command.DisableResourceWrites);
            try
            {
                await singleScrapService.ExecuteJobAsync(site.Name, job);
            }
            catch (Exception)
            {
                logger.LogWarning("Could not scrap site {Site}", site.Name);
            }
        }
    }
}
