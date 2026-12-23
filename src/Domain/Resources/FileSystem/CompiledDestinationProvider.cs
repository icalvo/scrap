using System.Reflection;
using Basic.Reference.Assemblies;
using HtmlAgilityPack;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Extensions.Logging;
using Scrap.Domain.Pages;

namespace Scrap.Domain.Resources.FileSystem;

public class CompiledDestinationProvider(
    FileSystemResourceRepositoryConfiguration config,
    IFileSystem fileSystem,
    ILogger<CompiledDestinationProvider> logger) : IDestinationProvider
{
    private static IDestinationProvider? _destinationProvider;

    public async Task<string> GetDestinationAsync(
        string destinationRootFolder,
        IPage page,
        int pageIndex,
        Uri resourceUrl,
        int resourceIndex)
    {
        var compiledDestinationProvider = await CompileAsync();
        return await compiledDestinationProvider.GetDestinationAsync(
            destinationRootFolder,
            page,
            pageIndex,
            resourceUrl,
            resourceIndex);
    }

    public Task ValidateAsync() => CompileAsync();

    private async Task<IDestinationProvider> CompileAsync()
    {
        if (_destinationProvider != null)
        {
            return _destinationProvider;
        }

        var destinationFolderPattern = config.PathFragments;
        var sourceCode = await GenerateSourceCodeAsync(destinationFolderPattern);
        logger.LogTrace("Source: {SourceCode}", Environment.NewLine + sourceCode);
        var assembly = CompileSourceCode(sourceCode);
        _destinationProvider = CreateDestinationProviderInstance(assembly);
        return _destinationProvider;
    }

    private static async Task<string> GenerateSourceCodeAsync(string[] destinationFolderPattern)
    {
        var sourceCode = await ReadTemplateAsync();
        var callChain = string.Join("", destinationFolderPattern.Select(p => $"ToArray({p}),\n"));
        sourceCode = sourceCode.Replace("/* DestinationPattern */", callChain);
        return sourceCode;
    }

    private static async Task<string> ReadTemplateAsync()
    {
        await using var stream =
            typeof(CompiledDestinationProvider).Assembly.GetManifestResourceStream(
                "Scrap.Domain.Resources.FileSystem.TemplateDestinationProvider.cs") ??
            throw new Exception("TemplateDestinationProvider resource not found");
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync();
    }

    private Assembly CompileSourceCode(string sourceCode)
    {
        logger.LogTrace("Compiling destination expression...");
        var syntaxTree = CSharpSyntaxTree.ParseText(sourceCode);

        // define other necessary objects for compilation
        var assemblyName = Path.GetRandomFileName();

#if NET11_0
        var frameworkReferences = Net110.References.All;
#elif NET10_0
        var frameworkReferences = Net100.References.All;
#else
#error Unsupported target framework
#endif
        var references = frameworkReferences.Concat(
            [
                MetadataReference.CreateFromFile(typeof(IDestinationProvider).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(HtmlDocument).Assembly.Location)
            ]).ToArray();

        // analyse and generate IL code from syntax tree
        var compilation = CSharpCompilation.Create(
            assemblyName,
            [syntaxTree],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        using var ms = new MemoryStream();
        // write IL code into memory
        var result = compilation.Emit(ms);

        if (!result.Success)
        {
            // handle exceptions
            var failures = result.Diagnostics.Where(
                diagnostic => diagnostic.IsWarningAsError || diagnostic.Severity == DiagnosticSeverity.Error).ToArray();

            foreach (var diagnostic in failures)
            {
                logger.LogTrace("{Message} at {Location}", diagnostic, LocationText(diagnostic));
            }

            logger.LogTrace("SOURCE CODE: {SourceCode}", sourceCode);

            throw new Exception($"Compilation error: {failures[0]} at {LocationText(failures[0])}.");
        }

        // load this 'virtual' DLL so that we can use
        ms.Seek(0, SeekOrigin.Begin);
        var assembly = Assembly.Load(ms.ToArray());
        return assembly;

        string LocationText(Diagnostic diagnostic)
        {
            var locationText = diagnostic.GetType().Name;
            var loc = diagnostic.Location;
            var pos = loc.GetLineSpan();
            locationText += $"({pos.Path}@{pos.StartLinePosition.Line + 1}:{pos.StartLinePosition.Character + 1})";

            if (loc.SourceTree != null)
            {
                locationText +=
                    $" near \"{loc.SourceTree.ToString().Substring(loc.SourceSpan.Start, loc.SourceSpan.Length)}\"";
            }

            return locationText;
        }
    }

    private IDestinationProvider CreateDestinationProviderInstance(Assembly assembly)
    {
        var typeName = "Scrap.Resources.FileSystem.TemplateDestinationProvider";
        var type = assembly.GetType(typeName) ?? throw new Exception($"Type {typeName} not found");
        var obj = Activator.CreateInstance(type, fileSystem) ?? throw new Exception("Could not activate instance");

        return (IDestinationProvider)obj;
    }
}
