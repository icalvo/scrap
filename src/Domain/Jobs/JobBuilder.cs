using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Scrap.Common;
using Scrap.Domain.Resources;
using Scrap.Domain.Sites;
using SharpX;

namespace Scrap.Domain.Jobs;

public class JobBuilder(
    ISiteRepository sitesRepository,
    IConfiguration configuration,
    IResourceRepositoryConfigurationValidator repositoryConfigurationValidator,
    ILogger<JobBuilder> logger) : IJobBuilder
{
    public Task<Maybe<(Job, string)>> BuildJobAsync(
        Maybe<NameOrRootUrl> argNameOrRootUrl,
        bool? fullScan,
        bool? downloadAlways,
        bool? disableMarkingVisited,
        bool? disableResourceWrites)
    {
        Debug.Assert(configuration != null, nameof(configuration) + " != null");
        var envName = configuration.SiteName();
        var envRootUrl = configuration.SiteRootUrl();

        var argRootUrl = argNameOrRootUrl.Map(nr => nr.MatchRootUrl(x => x.AbsoluteUri), Maybe.Nothing<string>)
            .FromJust();

        return GetSiteAsync(argNameOrRootUrl, NameOrRootUrl.Create(envName, envRootUrl.TryBuildUri())).MapAsync(
            site =>
            {
                logger.LogInformation("Site: {Site}", site.Name);

                var jobDto = BuildJob(
                    site,
                    argRootUrl,
                    envRootUrl,
                    fullScan,
                    downloadAlways,
                    disableMarkingVisited,
                    disableResourceWrites);
                return Task.FromResult((jobDto, site.Name));
            });
    }

    public Job BuildJob(
        Site site,
        string? argRootUrl,
        string? envRootUrl = null,
        bool? fullScan = null,
        bool? downloadAlways = null,
        bool? disableMarkingVisited = null,
        bool? disableResourceWrites = null) =>
        new(
            argRootUrl.TryBuildUri() ?? argRootUrl.TryBuildUri() ??
            site.RootUrl ?? throw new ArgumentException("No root URL provided", nameof(site)),
            site.ResourceType,
            AsyncLazy.Create(
                async () =>
                {
                    await repositoryConfigurationValidator.ValidateAsync(site.ResourceRepoArgs);
                    return site.ResourceRepoArgs ?? throw new ArgumentNullException();
                }),
            site.AdjacencyXPath,
            site.ResourceXPath,
            site.HttpRequestRetries,
            site.HttpRequestDelayBetweenRetries,
            fullScan,
            downloadAlways,
            disableMarkingVisited,
            disableResourceWrites);

    private Task<Maybe<Site>> GetSiteAsync(Maybe<NameOrRootUrl> argNameOrRootUrl, Maybe<NameOrRootUrl> envNameOrRootUrl)
    {
        var maybeNameOrUrl = argNameOrRootUrl.OrElse(envNameOrRootUrl);

        return maybeNameOrUrl.Map(
            either => either
                .MatchNameFirst(
                    n => sitesRepository.GetByNameAsync(n)
                        .DoIfNothingAsync(() => logger.LogWarning("Couldn't find site {Name}", n)),
                    uri => FindByRootUrl(uri.AbsoluteUri)).DoIfNothingAsync(
                    () => logger.LogWarning("No single site was found, nothing will be done")),
            () =>
            {
                logger.LogWarning(
                    "No data was provided for locating a site (name or root URL in arguments or environment)");
                return Task.FromResult(Maybe.Nothing<Site>());
            });

        async Task<Maybe<Site>> FindByRootUrl(string r)
        {
            var sites = await sitesRepository.FindByRootUrlAsync(r).ToArrayAsync();
            switch (sites.Length)
            {
                case 0:
                    logger.LogError("No site matches with {RootUrl}", r);
                    return Maybe.Nothing<Site>();
                case > 1:
                    logger.LogError("More than one site matched with {RootUrl}", r);
                    return Maybe.Nothing<Site>();
                default:
                    return Maybe.Just(sites[0]);
            }
        }
    }
}
