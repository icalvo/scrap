using Scrap.Domain.Resources.FileSystem;

namespace Scrap.Domain.Resources;

public class ResourceRepositoryConfigurationValidator(IDestinationProviderFactory destinationProviderFactory)
    : IResourceRepositoryConfigurationValidator
{
    public async Task ValidateAsync(IResourceRepositoryConfiguration? configuration)
    {
        switch (configuration)
        {
            case FileSystemResourceRepositoryConfiguration config:
                await (await destinationProviderFactory.BuildAsync(config)).ValidateAsync();
                break;
            case null:
                throw new ArgumentNullException(nameof(configuration), "There is no resource repo config");
            default:
                throw new InvalidOperationException(
                    $"Unknown resource repo config type: {configuration.GetType().Name}");
        }
    }
}
