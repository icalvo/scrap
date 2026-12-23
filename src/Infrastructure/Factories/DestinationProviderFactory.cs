using Microsoft.Extensions.Logging;
using Scrap.Domain.Resources.FileSystem;

namespace Scrap.Infrastructure.Factories;

public class DestinationProviderFactory(ILoggerFactory loggerFactory, IFileSystemFactory fileSystemFactory)
    : IDestinationProviderFactory
{
    public async Task<IDestinationProvider> BuildAsync(
        FileSystemResourceRepositoryConfiguration cfg)
    {
        return new CompiledDestinationProvider(cfg, await fileSystemFactory.BuildAsync(true), loggerFactory.CreateLogger<CompiledDestinationProvider>());
    }
}
