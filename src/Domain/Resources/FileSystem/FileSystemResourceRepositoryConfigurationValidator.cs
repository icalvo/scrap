namespace Scrap.Domain.Resources.FileSystem;

public class FileSystemResourceRepositoryConfigurationValidator(IDestinationProvider destinationProvider)
{
    public Task ValidateAsync() => destinationProvider.ValidateAsync();
}
