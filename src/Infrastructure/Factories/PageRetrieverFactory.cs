using Microsoft.Extensions.Logging;
using Scrap.Domain.Jobs;
using Scrap.Domain.Pages;

namespace Scrap.Infrastructure.Factories;

public class PageRetrieverFactory(
    IDownloadStreamProviderFactory downloadStreamProviderFactory,
    IAsyncPolicyFactory asyncPolicyFactory,
    ILoggerFactory loggerFactory) : IPageRetrieverFactory
{
    public IPageRetriever Build(Job job) =>
        new HttpPageRetriever(
            downloadStreamProviderFactory.Build(job),
            asyncPolicyFactory.Build(job, AsyncPolicyConfiguration.WithCache),
            asyncPolicyFactory.Build(job, AsyncPolicyConfiguration.WithoutCache),
            loggerFactory.CreateLogger<HttpPageRetriever>(),
            loggerFactory);
}
