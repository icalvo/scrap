using Microsoft.Extensions.Logging;
using Polly;
using Scrap.Domain.Downloads;
using Scrap.Domain.Jobs;
using Scrap.Domain.Pages;

namespace Scrap.Infrastructure.Factories;

public class DownloadStreamProviderFactory(
    IAsyncPolicyFactory asyncPolicyFactory,
    ILoggerFactory loggerFactory) : IDownloadStreamProviderFactory
{
    public IDownloadStreamProvider Build(Job job)
    {
        const string protocol = "http";
        var logger = loggerFactory.CreateLogger<HttpClientDownloadStreamProvider>();
        var pipeline = asyncPolicyFactory.Build(job, AsyncPolicyConfiguration.WithoutCache);

        switch (protocol)
        {
            case "http":
            case "https":
                DelegatingHandler[] wrappingHandlers = { new PollyMessageHandler(pipeline), new LoggingHandler(logger) };
                HttpMessageHandler primaryHandler = new HttpClientHandler();

                var handler = Enumerable.Reverse(wrappingHandlers).Aggregate(
                    primaryHandler,
                    (HttpMessageHandler accum, DelegatingHandler item) =>
                    {
                        item.InnerHandler = accum;
                        return item;
                    });

                var httpClient = new HttpClient(handler);
                return new HttpClientDownloadStreamProvider(httpClient);
            default:
                throw new ArgumentException($"Unknown URI protocol {protocol}", nameof(protocol));
        }
    }

    private class PollyMessageHandler(ResiliencePipeline pipeline) : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var context = ResilienceContextPool.Shared.Get(
                request.RequestUri?.AbsoluteUri ?? string.Empty,
                cancellationToken);
            try
            {
                return await pipeline.ExecuteAsync(
                    async (ctx, state) => await base.SendAsync(state, ctx.CancellationToken),
                    context,
                    request);
            }
            finally
            {
                ResilienceContextPool.Shared.Return(context);
            }
        }
    }

    private class LoggingHandler(ILogger logger) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            logger.LogRequest(request.Method.ToString(), request.RequestUri?.AbsoluteUri);
            return base.SendAsync(request, cancellationToken);
        }
    }
}
