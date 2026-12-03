using System.ComponentModel.DataAnnotations;
using Domain.Entities;
using Domain.Enums;

namespace Application.Requests;

// Body of PATCH /requests/{id}/status.
// With [ApiController], invalid values return 400 ValidationProblemDetails before the update runs.
public sealed class UpdateStatusRequest : IValidatableObject
{
    // A SQL Server rowversion is 8 bytes.
    public const int RowVersionLength = 8;

    // Used by the single and the Bulk update.
    public static readonly string InvalidRowVersionMessage =
        $"RowVersion must be the Base64 value of {RowVersionLength} bytes received with the request.";

    // EnumDataType rejects numeric values outside the enum, such as 9.
    [Required]
    [EnumDataType(typeof(RequestStatus))]
    public RequestStatus? Status { get; set; }

    // The Base64 RowVersion the client received with the request (RequestDto.RowVersion).
    [Required]
    public string? RowVersion { get; set; }

    // Who makes the change, saved in the status history. The system has no authentication,
    // so the client sends it. Required rejects empty and whitespace-only values.
    [Required]
    [StringLength(StatusHistory.ChangedByMaxLength)]
    public string? ChangedBy { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrEmpty(RowVersion) && DecodeRowVersion(RowVersion) is null)
        {
            yield return new ValidationResult(InvalidRowVersionMessage, [nameof(RowVersion)]);
        }
    }

    // Returns the bytes, or null if the value is not Base64 of exactly 8 bytes.
    public static byte[]? DecodeRowVersion(string value)
    {
        var bytes = new byte[RowVersionLength];
        return Convert.TryFromBase64String(value, bytes, out var written) && written == RowVersionLength
            ? bytes
            : null;
    }
}
