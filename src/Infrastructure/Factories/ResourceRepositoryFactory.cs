using Microsoft.Extensions.Logging;
using Scrap.Domain.Jobs;
using Scrap.Domain.Resources;
using Scrap.Domain.Resources.FileSystem;

namespace Scrap.Infrastructure.Factories;

public class ResourceRepositoryFactory(
    string? baseRootFolder,
    ILoggerFactory loggerFactory,
    IFileSystemFactory fileSystemFactory,
    IDestinationProviderFactory destinationProviderFactory,
    ILogger<ResourceRepositoryFactory> logger) : IResourceRepositoryFactory
{
    public async Task<IResourceRepository> BuildAsync(Job job)
    {
        logger.LogInformation("Resource File System: {FileSystemType}", fileSystemFactory.FileSystemType);
        return await job.ResourceRepoArgs.ValueAsync() switch
        {
            FileSystemResourceRepositoryConfiguration cfg => (IResourceRepository)await FileSystemResourceRepository.BuildAsync(
                await destinationProviderFactory.BuildAsync(cfg),
                cfg,
                loggerFactory.CreateLogger<FileSystemResourceRepository>(),
                baseRootFolder,
                fileSystemFactory,
                job.DisableResourceWrites),
            null => throw new ArgumentException("No Resource Repository found", nameof(job)),
            _ => throw new ArgumentException(
                $"Unknown resource processor config type: {job.ResourceRepoArgs.GetType().Name}",
                nameof(job))
        };
    }
}
