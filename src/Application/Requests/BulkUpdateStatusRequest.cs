using System.ComponentModel.DataAnnotations;
using Domain.Enums;

namespace Application.Requests;

// One request in a Bulk update: its id and the RowVersion the client received with it.
public sealed record BulkUpdateStatusItem(int Id, string? RowVersion);

// Body of POST /requests/bulk-status: every listed request moves to the same status.
// With [ApiController], invalid input returns 400 ValidationProblemDetails before anything is updated.
public sealed class BulkUpdateStatusRequest : IValidatableObject
{
    public const int MaxItems = 100;

    // EnumDataType rejects numeric values outside the enum, such as 9.
    [Required]
    [EnumDataType(typeof(RequestStatus))]
    public RequestStatus? Status { get; set; }

    // Who makes the change, saved in the status history (same rules as UpdateStatusRequest).
    [Required]
    [StringLength(UpdateStatusRequest.MaxChangedByLength)]
    public string? ChangedBy { get; set; }

    [Required]
    [Length(1, MaxItems)]
    public IReadOnlyList<BulkUpdateStatusItem>? Items { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Items is null || Items.Count is 0 or > MaxItems)
        {
            yield break;
        }

        var seenIds = new HashSet<int>();
        for (var index = 0; index < Items.Count; index++)
        {
            var item = Items[index];
            var prefix = $"{nameof(Items)}[{index}]";

            if (item is null)
            {
                yield return new ValidationResult("The item is required.", [prefix]);
                continue;
            }

            if (item.Id <= 0)
            {
                yield return new ValidationResult("Id must be a positive number.", [$"{prefix}.{nameof(item.Id)}"]);
            }
            else if (!seenIds.Add(item.Id))
            {
                yield return new ValidationResult(
                    $"Request {item.Id} appears more than once.", [$"{prefix}.{nameof(item.Id)}"]);
            }

            if (string.IsNullOrEmpty(item.RowVersion) || UpdateStatusRequest.DecodeRowVersion(item.RowVersion) is null)
            {
                yield return new ValidationResult(
                    $"RowVersion must be the Base64 value of {UpdateStatusRequest.RowVersionLength} bytes received with the request.",
                    [$"{prefix}.{nameof(item.RowVersion)}"]);
            }
        }
    }
}
