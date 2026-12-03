using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Enums;

namespace Application.Requests;

// Query string parameters for GET /requests.
// With [ApiController], invalid values return 400 ValidationProblemDetails before any query runs.
public sealed class RequestQueryParameters : IValidatableObject
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    // The query skips (Page - 1) * PageSize rows. This limit keeps that number within int range
    // for every allowed PageSize, so a huge page number returns 400 instead of failing in SQL.
    public const int MaxPage = int.MaxValue / MaxPageSize;

    [Range(1, MaxPage)]
    public int Page { get; set; } = 1;

    [Range(1, MaxPageSize)]
    public int PageSize { get; set; } = DefaultPageSize;

    // EnumDataType rejects numeric values outside the enum, such as status=9.
    [EnumDataType(typeof(RequestStatus))]
    public RequestStatus? Status { get; set; }

    [EnumDataType(typeof(RequestPriority))]
    public RequestPriority? Priority { get; set; }

    [StringLength(Request.OrganizationNameMaxLength)]
    public string? OrganizationName { get; set; }

    [StringLength(Request.AssignedToMaxLength)]
    public string? AssignedTo { get; set; }

    public DateTime? CreatedFrom { get; set; }

    public DateTime? CreatedTo { get; set; }

    // Longer text cannot match any Title or OrganizationName.
    [StringLength(Request.TitleMaxLength)]
    public string? Search { get; set; }

    [EnumDataType(typeof(RequestSortField))]
    public RequestSortField SortBy { get; set; } = RequestSortField.CreatedAt;

    [EnumDataType(typeof(SortDirection))]
    public SortDirection SortDirection { get; set; } = SortDirection.Desc;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CreatedFrom > CreatedTo)
        {
            yield return new ValidationResult(
                "CreatedFrom must be earlier than or equal to CreatedTo.",
                [nameof(CreatedFrom), nameof(CreatedTo)]);
        }
    }
}
