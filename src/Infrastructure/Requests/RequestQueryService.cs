using Application.Common;
using Application.Requests;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Requests;

// Builds the request list query as IQueryable, so filtering, sorting and paging all run in SQL.
// Only the requested page, projected to DTOs, is loaded into memory.
public class RequestQueryService(AppDbContext dbContext, RequestSummaryCache summaryCache) : IRequestQueryService
{
    // Compares characters by their code, used by the text search.
    private const string BinaryCollation = "Latin1_General_100_BIN2";

    public async Task<PagedResult<RequestDto>> GetRequestsAsync(
        RequestQueryParameters parameters, CancellationToken cancellationToken)
    {
        var query = ApplyFilters(dbContext.Requests.AsNoTracking(), parameters);

        var totalCount = await query.CountAsync(cancellationToken);

        // Two steps in one SQL query: the subquery finds the Ids of the page, and only those rows are loaded.
        // Sorting only Ids lets SQL Server use the index order, or sort narrow rows. Sorting the full rows
        // needed about 80MB of memory for a deep page, and concurrent deep pages waited for it until they timed out.
        var pageIds = ApplySorting(query, parameters.SortBy, parameters.SortDirection)
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .Select(r => r.Id);

        var items = await ApplySorting(
                dbContext.Requests.AsNoTracking().Where(r => pageIds.Contains(r.Id)),
                parameters.SortBy, parameters.SortDirection)
            .Select(RequestMappings.ToDto)
            .ToListAsync(cancellationToken);

        return new PagedResult<RequestDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }

    // Served from the cache when possible. The summary is loaded again after a status change or after the expiration.
    public Task<RequestSummaryDto> GetSummaryAsync(CancellationToken cancellationToken) =>
        summaryCache.GetOrLoadAsync(LoadSummaryAsync, cancellationToken);

    // Two GROUP BY queries. Only the count rows (4 statuses, 3 priorities) are loaded into memory.
    private async Task<RequestSummaryDto> LoadSummaryAsync(CancellationToken cancellationToken)
    {
        var statusCounts = await dbContext.Requests
            .GroupBy(r => r.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Status, row => row.Count, cancellationToken);

        var priorityCounts = await dbContext.Requests
            .GroupBy(r => r.Priority)
            .Select(group => new { Priority = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Priority, row => row.Count, cancellationToken);

        return RequestSummaryDto.Create(statusCounts, priorityCounts);
    }

    // DISTINCT over IX_Requests_OrganizationName: the index is already sorted by name, so SQL Server
    // reads it once in order and returns only the distinct names (500 in the seed data).
    public async Task<IReadOnlyList<string>> GetOrganizationsAsync(CancellationToken cancellationToken) =>
        await dbContext.Requests
            .Select(r => r.OrganizationName)
            .Distinct()
            .OrderBy(name => name)
            .ToListAsync(cancellationToken);

    // DISTINCT over IX_Requests_AssignedTo_Status, which starts with AssignedTo (25 names in the seed data).
    // Unassigned requests are left out.
    public async Task<IReadOnlyList<string>> GetAssigneesAsync(CancellationToken cancellationToken) =>
        await dbContext.Requests
            .Where(r => r.AssignedTo != null)
            .Select(r => r.AssignedTo!)
            .Distinct()
            .OrderBy(name => name)
            .ToListAsync(cancellationToken);

    // Two queries: the existence check tells 404 apart from a request with no changes yet.
    // The history query is served by IX_StatusHistory_RequestId_ChangedAt, read backwards for newest first.
    public async Task<IReadOnlyList<StatusHistoryDto>?> GetHistoryAsync(int id, CancellationToken cancellationToken)
    {
        if (!await dbContext.Requests.AnyAsync(r => r.Id == id, cancellationToken))
        {
            return null;
        }

        return await dbContext.StatusHistory
            .AsNoTracking()
            .Where(h => h.RequestId == id)
            .OrderByDescending(h => h.ChangedAt)
            .ThenByDescending(h => h.Id)
            .Select(StatusHistoryDto.FromEntity)
            .ToListAsync(cancellationToken);
    }

    private static IQueryable<Request> ApplyFilters(IQueryable<Request> query, RequestQueryParameters parameters)
    {
        if (parameters.Status is { } status)
        {
            query = query.Where(r => r.Status == status);
        }

        if (parameters.Priority is { } priority)
        {
            query = query.Where(r => r.Priority == priority);
        }

        // Exact match, so SQL Server can seek the OrganizationName and AssignedTo indexes.
        // Partial text matching is handled by the search parameter.
        if (!string.IsNullOrWhiteSpace(parameters.OrganizationName))
        {
            var organizationName = parameters.OrganizationName.Trim();
            query = query.Where(r => r.OrganizationName == organizationName);
        }

        if (!string.IsNullOrWhiteSpace(parameters.AssignedTo))
        {
            var assignedTo = parameters.AssignedTo.Trim();
            query = query.Where(r => r.AssignedTo == assignedTo);
        }

        // Free-text search in Title or OrganizationName. Contains becomes LIKE '%...%' with ESCAPE,
        // so %, _ and [ in the input are matched as plain characters. The input is sent as a parameter.
        // A text in the middle of a value cannot use an index, so every row is compared. A binary compare
        // is about 5 times faster than the database collation; LOWER on both sides keeps English
        // case-insensitive. The collation changes only here, not in the columns (docs/performance).
        if (!string.IsNullOrWhiteSpace(parameters.Search))
        {
            var search = parameters.Search.Trim().ToLowerInvariant();
            query = query.Where(r =>
                EF.Functions.Collate(r.Title.ToLower(), BinaryCollation).Contains(search) ||
                EF.Functions.Collate(r.OrganizationName.ToLower(), BinaryCollation).Contains(search));
        }

        // The date range is inclusive on both ends.
        if (parameters.CreatedFrom is { } createdFrom)
        {
            var fromUtc = ToUtc(createdFrom);
            query = query.Where(r => r.CreatedAt >= fromUtc);
        }

        if (parameters.CreatedTo is { } createdTo)
        {
            var toUtc = ToUtc(createdTo);
            query = query.Where(r => r.CreatedAt <= toUtc);
        }

        return query;
    }

    // Id is always the secondary sort key, so rows with equal values keep a stable order across pages.
    private static IQueryable<Request> ApplySorting(
        IQueryable<Request> query, RequestSortField sortBy, SortDirection direction)
    {
        var ascending = direction == SortDirection.Asc;

        return sortBy switch
        {
            RequestSortField.Priority => ascending
                ? query.OrderBy(r => r.Priority).ThenBy(r => r.Id)
                : query.OrderByDescending(r => r.Priority).ThenByDescending(r => r.Id),
            RequestSortField.Title => ascending
                ? query.OrderBy(r => r.Title).ThenBy(r => r.Id)
                : query.OrderByDescending(r => r.Title).ThenByDescending(r => r.Id),
            _ => ascending
                ? query.OrderBy(r => r.CreatedAt).ThenBy(r => r.Id)
                : query.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
        };
    }

    // Dates are stored in UTC. Model binding returns local time for values with "Z"
    // and Unspecified for values without a time zone, which are treated as UTC.
    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Local => value.ToUniversalTime(),
        DateTimeKind.Unspecified => DateTime.SpecifyKind(value, DateTimeKind.Utc),
        _ => value
    };
}
