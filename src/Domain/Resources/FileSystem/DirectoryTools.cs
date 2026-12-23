namespace Scrap.Domain.Resources.FileSystem;

public class DirectoryTools(IRawFileSystem fileSystem)
{
    public async Task CreateIfNotExistAsync(string path)
    {
        if (!await fileSystem.DirectoryExistsAsync(path))
        {
            await fileSystem.DirectoryCreateAsync(path);
        }
    }

    public Task CreateAsync(string path) => fileSystem.DirectoryCreateAsync(path);
    public Task<bool> ExistsAsync(string path) => fileSystem.DirectoryExistsAsync(path);
}
