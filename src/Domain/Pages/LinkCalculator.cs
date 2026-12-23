using Microsoft.Extensions.Logging;

namespace Scrap.Domain.Pages;

public class LinkCalculator(ILogger<LinkCalculator> logger, IVisitedPageRepository visitedPageRepository) : ILinkCalculator
{
    public async IAsyncEnumerable<Uri> CalculateLinks(IPage page, XPath? adjacencyXPath)
    {
        if (adjacencyXPath == null)
        {
            yield break;
        }

        var links = page.Links(adjacencyXPath).ToArray();
        if (links.Length == 0)
        {
            logger.LogTrace("No links at {PageUri}", page.Uri);
            yield break;
        }

        foreach (var link in links)
        {
            if (await visitedPageRepository.ExistsAsync(link))
            {
                logger.LogDebug("Page {Link} already visited", link);
                continue;
            }

            yield return link;
        }
    }
}
