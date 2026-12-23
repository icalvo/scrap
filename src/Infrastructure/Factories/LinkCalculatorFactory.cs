using Microsoft.Extensions.Logging;
using Scrap.Domain.Jobs;
using Scrap.Domain.Pages;

namespace Scrap.Infrastructure.Factories;

public class LinkCalculatorFactory(
    ILoggerFactory loggerFactory,
    IVisitedPageRepositoryFactory visitedPageRepositoryFactory) : ILinkCalculatorFactory
{
    public ILinkCalculator Build(Job job) =>
        job.FullScan
            ? new FullScanLinkCalculator(loggerFactory.CreateLogger<FullScanLinkCalculator>())
            : new LinkCalculator(
                loggerFactory.CreateLogger<LinkCalculator>(),
                visitedPageRepositoryFactory.Build(job));
}
