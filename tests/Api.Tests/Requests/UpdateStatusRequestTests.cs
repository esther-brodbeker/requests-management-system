using System.ComponentModel.DataAnnotations;
using Application.Requests;
using Domain.Enums;

namespace Api.Tests.Requests;

public class UpdateStatusRequestTests
{
    // Base64 of 8 bytes, the size of a SQL Server rowversion.
    private const string ValidRowVersion = "AAAAAAAAB9E=";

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
        var request = new UpdateStatusRequest { Status = RequestStatus.Completed, RowVersion = ValidRowVersion };

        Assert.Empty(Validate(request));
        Assert.Equal(UpdateStatusRequest.RowVersionLength, UpdateStatusRequest.DecodeRowVersion(ValidRowVersion)!.Length);
    }

    [Theory]
    [InlineData(null)]
    [InlineData((RequestStatus)9)]
    public void MissingOrUndefinedStatus_IsInvalid(RequestStatus? status)
    {
        var results = Validate(new UpdateStatusRequest { Status = status, RowVersion = ValidRowVersion });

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
        var results = Validate(new UpdateStatusRequest { Status = RequestStatus.Completed, RowVersion = rowVersion });

        Assert.True(HasErrorFor(results, nameof(UpdateStatusRequest.RowVersion)));
    }
}
