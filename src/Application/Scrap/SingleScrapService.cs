using Microsoft.Extensions.Logging;
using Scrap.Domain;
using Scrap.Domain.Jobs;

namespace Scrap.Application.Scrap;

public class SingleScrapService(
    IScrapDownloadsService scrapDownloadsService,
    IScrapTextService scrapTextService,
    ILogger<SingleScrapService> logger) : ISingleScrapService
{
    public async Task ExecuteJobAsync(string siteName, Job job)
    {
        logger.LogInformation("Starting {Site}...", siteName);
        await (job.ResourceType switch
        {
            ResourceType.DownloadLink => scrapDownloadsService.DownloadLinksAsync(job),
            ResourceType.Text => scrapTextService.ScrapTextAsync(job),
            _ => throw new Exception("Invalid resource type")
        });
        logger.LogInformation("Finished!");
    }
}
