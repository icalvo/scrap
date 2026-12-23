using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Configuration;

namespace Scrap.CommandLine.Commands;

[SuppressMessage("ReSharper", "ClassNeverInstantiated.Global")]
internal sealed class ShowConfigVerb(IConfiguration configuration) : IVerb<ShowConfigVerb, ShowConfigOptions>
{
    public Task ExecuteAsync(ShowConfigOptions options)
    {
        Debug.Assert(configuration != null, nameof(configuration) + " != null");
        var root = (IConfigurationRoot)configuration;
        Console.WriteLine(root.GetDebugView());
        return Task.CompletedTask;
    }
}
