namespace Scrap.Infrastructure.FileSystems;

public class LocalFileSystemDropboxRefreshTokenRepository(string tokenFile) : IDropboxRefreshTokenRepository
{
    public async Task<string?> GetTokenAsync()
    {
        if (File.Exists(tokenFile))
        {
            return await File.ReadAllTextAsync(tokenFile);
        }

        return null;
    }

    public Task WriteTokenAsync(string refreshToken) => File.WriteAllTextAsync(tokenFile, refreshToken);
}
