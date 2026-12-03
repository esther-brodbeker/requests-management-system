using Application.Requests;
using Domain.Enums;
using Infrastructure.Requests;
using Microsoft.Extensions.Caching.Memory;

namespace Api.Tests.Requests;

public sealed class RequestSummaryCacheTests : IDisposable
{
    private readonly MemoryCache memoryCache = new(new MemoryCacheOptions());
    private readonly RequestSummaryCache summaryCache;

    public RequestSummaryCacheTests() => summaryCache = new RequestSummaryCache(memoryCache);

    public void Dispose() => memoryCache.Dispose();

    // Stands in for the database: each load returns a summary with the next total (1, 2, 3...),
    // so a test can tell a cached summary from a newly loaded one.
    private int loadCount;

    private Task<RequestSummaryDto> Load(CancellationToken cancellationToken)
    {
        loadCount++;
        return Task.FromResult(Summary(loadCount));
    }

    private static RequestSummaryDto Summary(int total) =>
        RequestSummaryDto.Create(new Dictionary<RequestStatus, int> { [RequestStatus.New] = total }, new Dictionary<RequestPriority, int>());

    private Task<RequestSummaryDto> Get(Func<CancellationToken, Task<RequestSummaryDto>>? load = null) =>
        summaryCache.GetOrLoadAsync(load ?? Load, CancellationToken.None);

    [Fact]
    public async Task SecondRead_IsServedFromCache()
    {
        var first = await Get();
        var second = await Get();

        Assert.Equal(1, loadCount);
        Assert.Same(first, second);
    }

    [Fact]
    public async Task Invalidate_LoadsTheSummaryAgain()
    {
        await Get();

        summaryCache.Invalidate();
        var afterUpdate = await Get();

        Assert.Equal(2, loadCount);
        Assert.Equal(2, afterUpdate.TotalCount);
    }

    [Fact]
    public async Task InvalidateDuringLoad_DoesNotCacheTheOutdatedSummary()
    {
        // A status update is saved while the summary is being loaded.
        var loadedDuringUpdate = await Get(async cancellationToken =>
        {
            var summary = await Load(cancellationToken);
            summaryCache.Invalidate();
            return summary;
        });

        var next = await Get();

        Assert.Equal(1, loadedDuringUpdate.TotalCount);
        Assert.Equal(2, loadCount);
        Assert.Equal(2, next.TotalCount);
    }

    [Fact]
    public async Task FailedLoad_IsNotCached()
    {
        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            Get(_ => Task.FromException<RequestSummaryDto>(new OperationCanceledException())));

        var next = await Get();

        Assert.Equal(1, loadCount);
        Assert.Equal(1, next.TotalCount);
    }
}
