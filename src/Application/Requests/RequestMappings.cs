using System.Linq.Expressions;
using Domain.Entities;

namespace Application.Requests;

public static class RequestMappings
{
    // A single mapping, written as an expression so EF Core translates it to SQL
    // and selects only the columns the DTO needs.
    public static readonly Expression<Func<Request, RequestDto>> ToDto = request => new RequestDto(
        request.Id,
        request.Title,
        request.OrganizationName,
        request.Status,
        request.Priority,
        request.AssignedTo,
        request.CreatedAt,
        request.UpdatedAt,
        Convert.ToBase64String(request.RowVersion));

    // The same mapping, compiled once, for an entity that is already loaded into memory.
    private static readonly Func<Request, RequestDto> CompiledToDto = ToDto.Compile();

    public static RequestDto Map(Request request) => CompiledToDto(request);
}
