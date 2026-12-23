using Microsoft.Extensions.Logging;
using Scrap.Domain.Sites;
using SharpX;

namespace Scrap.Application.Sites;

public class SiteApplicationService(ISiteRepository siteRepository, ILogger<SiteApplicationService> logger)
    : ISiteApplicationService
{
    public async Task<Maybe<SiteDto>> FindByNameAsync(string siteName)
    {
        logger.LogDebug("Getting site called {Site}", siteName);
        return (await siteRepository.GetByNameAsync(siteName)).Map(x => x.ToDto());
    }

    public IAsyncEnumerable<SiteDto> GetAllAsync()
    {
        logger.LogDebug("Getting all sites");
        return siteRepository.ListAsync().Select(x => x.ToDto());
    }

    public IAsyncEnumerable<SiteDto> FindByRootUrlAsync(string rootUrl) =>
        siteRepository.FindByRootUrlAsync(rootUrl).Select(x => x.ToDto());
}
