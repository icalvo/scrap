namespace Scrap.Domain.Resources.FileSystem;

public class FileTools(IRawFileSystem fileSystem)
{
    public Task<bool> ExistsAsync(string path) => fileSystem.FileExistsAsync(path);
    public Task WriteAsync(string destinationPath, Stream stream) => fileSystem.FileWriteAsync(destinationPath, stream);
    public Task WriteAllTextAsync(string filePath, string content) => fileSystem.FileWriteAllTextAsync(filePath, content);
    public Task<Stream> OpenReadAsync(string filePath) => fileSystem.FileOpenReadAsync(filePath);
    public Task<string> ReadAllTextAsync(string filePath) => fileSystem.FileReadAllTextAsync(filePath);
}
