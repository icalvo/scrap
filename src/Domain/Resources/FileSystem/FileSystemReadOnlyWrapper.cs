namespace Scrap.Domain.Resources.FileSystem;

public class FileSystemReadOnlyWrapper(IRawFileSystem fileSystemImplementation) : IRawFileSystem
{
    public Task DirectoryCreateAsync(string path) => Task.CompletedTask;

    public Task<bool> FileExistsAsync(string path) => fileSystemImplementation.FileExistsAsync(path);

    public Task FileWriteAsync(string destinationPath, Stream stream) => Task.CompletedTask;

    public Task FileWriteAllTextAsync(string filePath, string content) => Task.CompletedTask;

    public Task<Stream> FileOpenReadAsync(string filePath) => fileSystemImplementation.FileOpenReadAsync(filePath);

    public string PathCombine(string baseDirectory, string filePath) => fileSystemImplementation.PathCombine(baseDirectory, filePath);

    public Task<string> FileReadAllTextAsync(string filePath) => fileSystemImplementation.FileReadAllTextAsync(filePath);

    public string PathGetRelativePath(string relativeTo, string path) => fileSystemImplementation.PathGetRelativePath(relativeTo, path);

    public string PathGetDirectoryName(string destinationPath) => fileSystemImplementation.PathGetDirectoryName(destinationPath);

    public string PathNormalizeFolderSeparator(string path) => fileSystemImplementation.PathNormalizeFolderSeparator(path);
    public bool IsReadOnly => true;
    public string DefaultGlobalUserConfigFile => fileSystemImplementation.DefaultGlobalUserConfigFile;
    public Task<bool> DirectoryExistsAsync(string path) => fileSystemImplementation.DirectoryExistsAsync(path);

    public string PathReplaceForbiddenChars(string path, string replacement = "") =>
        fileSystemImplementation.PathReplaceForbiddenChars(path, replacement);
}
