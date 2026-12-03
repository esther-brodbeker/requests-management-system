using Application.Requests;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;

namespace Infrastructure.Requests;

// Caches the request summary in the server's memory. Registered as a Singleton: one cache for all requests.
// The summary is the same for every user and changes only when a status changes, so one fixed key is enough.
// With several server instances each one has its own copy; see the D3 spec for the changes needed then.
public sealed class RequestSummaryCache(IMemoryCache cache)
{
    // A safety net for changes that do not go through this server's API (reseeding, another instance).
    public static readonly TimeSpan Expiration = TimeSpan.FromSeconds(60);

    private const string Key = "requests:summary";

    // Cancelled by Invalidate. Every cached summary depends on the source that was current when it started loading.
    private CancellationTokenSource invalidation = new();

    public async Task<RequestSummaryDto> GetOrLoadAsync(
        Func<CancellationToken, Task<RequestSummaryDto>> load, CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(Key, out RequestSummaryDto? cached))
        {
            return cached!;
        }

        // Taken before loading: if a status update is saved while the summary is loading, this token is
        // already cancelled when the result is stored, so IMemoryCache does not keep the possibly outdated result.
        var changeToken = new CancellationChangeToken(Volatile.Read(ref invalidation).Token);

        var summary = await load(cancellationToken);

        cache.Set(Key, summary, new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(Expiration)
            .AddExpirationToken(changeToken));

        return summary;
    }

    // Called after status changes are saved. Removes the cached summary and marks a summary
    // that is loading right now as outdated.
    // The previous source is not disposed: a request that is loading may still hold its token.
    // A source without a timer holds no unmanaged resources, so the garbage collector releases it.
    public void Invalidate() =>
        Interlocked.Exchange(ref invalidation, new CancellationTokenSource()).Cancel();
}
