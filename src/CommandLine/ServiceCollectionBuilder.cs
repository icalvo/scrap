using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Scrap.Application;
using Scrap.Domain;
using Scrap.Infrastructure;

namespace Scrap.CommandLine;

public class ServiceCollectionBuilder(IConfiguration configuration, IOAuthCodeGetter oAuthCodeGetter)
{
    public IServiceCollection Build()
    {
        Debug.Assert(configuration != null, nameof(configuration) + " != null");
        return new ServiceCollection().ConfigureDomainServices().ConfigureApplicationServices()
            .ConfigureInfrastructureServices(configuration, oAuthCodeGetter);
    }
}
