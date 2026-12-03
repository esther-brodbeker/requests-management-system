using System.ComponentModel.DataAnnotations;
using Application.Requests;
using Domain.Entities;
using Domain.Enums;

namespace Api.Tests.Requests;

public class UpdateStatusRequestTests
{
    // Base64 of 8 bytes, the size of a SQL Server rowversion.
    private const string ValidRowVersion = "AAAAAAAAB9E=";
    private const string ValidChangedBy = "דוד כהן";

    private static List<ValidationResult> Validate(UpdateStatusRequest request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);
        return results;
    }

    private static bool HasErrorFor(List<ValidationResult> results, string memberName) =>
        results.Any(result => result.MemberNames.Contains(memberName));

    [Fact]
    public void ValidRequest_HasNoErrors()
    {
        var request = new UpdateStatusRequest { Status = RequestStatus.Completed, RowVersion = ValidRowVersion, ChangedBy = ValidChangedBy };

        Assert.Empty(Validate(request));
        Assert.Equal(UpdateStatusRequest.RowVersionLength, UpdateStatusRequest.DecodeRowVersion(ValidRowVersion)!.Length);
    }

    [Theory]
    [InlineData(null)]
    [InlineData((RequestStatus)9)]
    public void MissingOrUndefinedStatus_IsInvalid(RequestStatus? status)
    {
        var results = Validate(new UpdateStatusRequest { Status = status, RowVersion = ValidRowVersion, ChangedBy = ValidChangedBy });

        Assert.True(HasErrorFor(results, nameof(UpdateStatusRequest.Status)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not base64!")]
    [InlineData("AAAA")]              // 3 bytes
    [InlineData("AAAAAAAAAAAAAA==")]  // 10 bytes
    public void MissingOrMalformedRowVersion_IsInvalid(string? rowVersion)
    {
        var results = Validate(new UpdateStatusRequest { Status = RequestStatus.Completed, RowVersion = rowVersion, ChangedBy = ValidChangedBy });

        Assert.True(HasErrorFor(results, nameof(UpdateStatusRequest.RowVersion)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void MissingOrBlankChangedBy_IsInvalid(string? changedBy)
    {
        var results = Validate(new UpdateStatusRequest
        {
            Status = RequestStatus.Completed,
            RowVersion = ValidRowVersion,
            ChangedBy = changedBy
        });

        Assert.True(HasErrorFor(results, nameof(UpdateStatusRequest.ChangedBy)));
    }

    [Fact]
    public void ChangedBy_LongerThanTheColumn_IsInvalid_AndAtTheLimit_IsValid()
    {
        var tooLong = new UpdateStatusRequest
        {
            Status = RequestStatus.Completed,
            RowVersion = ValidRowVersion,
            ChangedBy = new string('א', StatusHistory.ChangedByMaxLength + 1)
        };
        var atLimit = new UpdateStatusRequest
        {
            Status = RequestStatus.Completed,
            RowVersion = ValidRowVersion,
            ChangedBy = new string('א', StatusHistory.ChangedByMaxLength)
        };

        Assert.True(HasErrorFor(Validate(tooLong), nameof(UpdateStatusRequest.ChangedBy)));
        Assert.Empty(Validate(atLimit));
    }
}
