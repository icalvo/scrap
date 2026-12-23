using Microsoft.Extensions.Logging;
using Scrap.Common;
using Scrap.Domain;
using Scrap.Domain.Jobs;
using Scrap.Domain.Pages;
using Scrap.Domain.Resources;

namespace Scrap.Application.Download;

public class DownloadApplicationService(
    IPageRetrieverFactory pageRetrieverFactory,
    IResourceRepositoryFactory resourceRepositoryFactory,
    IDownloadStreamProviderFactory downloadStreamProviderFactory,
    IJobBuilder jobBuilder,
    ILogger<DownloadApplicationService> logger) : IDownloadApplicationService
{
    public Task DownloadAsync(IDownloadCommand command) =>
        jobBuilder.BuildJobAsync(command.NameOrRootUrl, false, command.DownloadAlways, true, false)
            .DoAsync(x => DownloadAsync(x.job, command));

    private async Task DownloadAsync(Job job, IDownloadCommand command)
    {
        if (job.ResourceType != ResourceType.DownloadLink)
        {
            throw new Exception();
        }

        var resourceRepository = await resourceRepositoryFactory.BuildAsync(job);
        var pageRetriever = pageRetrieverFactory.Build(job);
        var page = await pageRetriever.GetPageAsync(command.PageUrl);

        var info = new ResourceInfo(page, command.PageIndex, command.ResourceUrl, command.ResourceIndex);
        if (await IsNotDownloadedAsync(info, resourceRepository, job.DownloadAlways))
        {
            var downloadStreamProvider = downloadStreamProviderFactory.Build(job);
            var stream = await downloadStreamProvider.GetStreamAsync(command.ResourceUrl);
            await resourceRepository.UpsertAsync(info, stream);
            logger.LogInformation(
                "Downloaded {Url} to {Key}",
                info.ResourceUrl,
                await resourceRepository.GetKeyAsync(info));
        }
    }

    private async ValueTask<bool> IsNotDownloadedAsync(
        ResourceInfo info,
        IResourceRepository resourceRepository,
        bool downloadAlways)
    {
        if (downloadAlways)
        {
            return true;
        }

        var exists = await resourceRepository.ExistsAsync(info);
        if (!exists)
        {
            return true;
        }

        var key = await resourceRepository.GetKeyAsync(info);
        logger.LogDebug("{Resource} already downloaded", key);

        return false;
    }
}
