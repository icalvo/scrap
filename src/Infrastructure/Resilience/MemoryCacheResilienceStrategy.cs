using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Polly;
using Scrap.Infrastructure;

namespace Scrap.Infrastructure.Resilience;

internal sealed class MemoryCacheResilienceStrategy(IMemoryCache cache, TimeSpan ttl, ILogger logger) : ResilienceStrategy
{
    protected override async ValueTask<Outcome<TResult>> ExecuteCore<TResult, TState>(
        Func<ResilienceContext, TState, ValueTask<Outcome<TResult>>> callback,
        ResilienceContext context,
        TState state)
    {
        var key = context.OperationKey;
        if (!string.IsNullOrEmpty(key) && cache.TryGetValue(key, out TResult? cached) && cached is not null)
        {
            logger.LogRequest("CACHED", key);
            return Outcome.FromResult(cached);
        }

        var outcome = await callback(context, state).ConfigureAwait(context.ContinueOnCapturedContext);

        if (!string.IsNullOrEmpty(key) && outcome is { Exception: null, Result: not null })
        {
            cache.Set(key, outcome.Result, ttl);
        }

        return outcome;
    }
}
