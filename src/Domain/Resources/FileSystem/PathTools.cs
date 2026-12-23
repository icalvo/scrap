namespace Scrap.Domain.Resources.FileSystem;

public class PathTools(IRawFileSystem fileSystem)
{
    public string Combine(string baseDirectory, string filePath) => fileSystem.PathCombine(baseDirectory, filePath);
    public string GetRelativePath(string relativeTo, string path) => fileSystem.PathGetRelativePath(relativeTo, path);
    public string GetDirectoryName(string destinationPath) => fileSystem.PathGetDirectoryName(destinationPath);
    public string NormalizeFolderSeparator(string path) => fileSystem.PathNormalizeFolderSeparator(path);

    public string ReplaceForbiddenChars(string path, string replacement = "") =>
        fileSystem.PathReplaceForbiddenChars(path, replacement);
}
