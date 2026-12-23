using Microsoft.Extensions.Logging;

namespace Scrap.Domain.Pages;

public class FullScanLinkCalculator(ILogger<FullScanLinkCalculator> logger) : ILinkCalculator
{
    public IAsyncEnumerable<Uri> CalculateLinks(IPage page, XPath? adjacencyXPath)
    {
        if (adjacencyXPath == null)
        {
            return Enumerable.Empty<Uri>().ToAsyncEnumerable();
        }

        var links = page.Links(adjacencyXPath).ToArray();
        if (links.Length == 0)
        {
            logger.LogTrace("No links at {PageUri}", page.Uri);
            return Enumerable.Empty<Uri>().ToAsyncEnumerable();
        }

        return links.ToAsyncEnumerable();
    }
}
