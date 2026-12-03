using System.ComponentModel.DataAnnotations;
using Application.Requests;
using Domain.Entities;
using Domain.Enums;

namespace Api.Tests.Requests;

public class BulkUpdateStatusRequestTests
{
    // Base64 of 8 bytes, the size of a SQL Server rowversion.
    private const string ValidRowVersion = "AAAAAAAAB9E=";

    private static List<BulkUpdateStatusItem> Items(int count) =>
        Enumerable.Range(1, count).Select(id => new BulkUpdateStatusItem(id, ValidRowVersion)).ToList();

    private static BulkUpdateStatusRequest ValidRequest(IReadOnlyList<BulkUpdateStatusItem>? items) => new()
    {
        Status = RequestStatus.Completed,
        ChangedBy = "דוד כהן",
        Items = items
    };

    private static List<ValidationResult> Validate(BulkUpdateStatusRequest request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);
        return results;
    }

    private static bool HasErrorFor(List<ValidationResult> results, string memberName) =>
        results.Any(result => result.MemberNames.Contains(memberName));

    [Theory]
    [InlineData(1)]
    [InlineData(BulkUpdateStatusRequest.MaxItems)]
    public void ValidRequest_HasNoErrors(int count)
    {
        Assert.Empty(Validate(ValidRequest(Items(count))));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(BulkUpdateStatusRequest.MaxItems + 1)]
    public void MissingEmptyOrTooManyItems_IsInvalid(int? count)
    {
        var results = Validate(ValidRequest(count is null ? null : Items(count.Value)));

        Assert.True(HasErrorFor(results, nameof(BulkUpdateStatusRequest.Items)));
    }

    [Fact]
    public void DuplicateId_IsInvalid_AndNamesTheSecondItem()
    {
        var items = new List<BulkUpdateStatusItem>
        {
            new(7, ValidRowVersion),
            new(8, ValidRowVersion),
            new(7, ValidRowVersion)
        };

        var results = Validate(ValidRequest(items));

        Assert.True(HasErrorFor(results, "Items[2].Id"));
        Assert.False(HasErrorFor(results, "Items[0].Id"));
    }

    [Theory]
    [InlineData(0, ValidRowVersion, "Items[1].Id")]
    [InlineData(-5, ValidRowVersion, "Items[1].Id")]
    [InlineData(2, null, "Items[1].RowVersion")]
    [InlineData(2, "", "Items[1].RowVersion")]
    [InlineData(2, "not base64!", "Items[1].RowVersion")]
    [InlineData(2, "AAAA", "Items[1].RowVersion")]
    public void InvalidItem_IsInvalid_AndNamesItsPosition(int id, string? rowVersion, string expectedMember)
    {
        var items = new List<BulkUpdateStatusItem> { new(1, ValidRowVersion), new(id, rowVersion) };

        var results = Validate(ValidRequest(items));

        Assert.True(HasErrorFor(results, expectedMember));
    }

    [Fact]
    public void MissingOrUndefinedStatus_IsInvalid()
    {
        var missing = ValidRequest(Items(1));
        missing.Status = null;
        var undefined = ValidRequest(Items(1));
        undefined.Status = (RequestStatus)9;

        Assert.True(HasErrorFor(Validate(missing), nameof(BulkUpdateStatusRequest.Status)));
        Assert.True(HasErrorFor(Validate(undefined), nameof(BulkUpdateStatusRequest.Status)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void MissingOrBlankChangedBy_IsInvalid(string? changedBy)
    {
        var request = ValidRequest(Items(1));
        request.ChangedBy = changedBy;

        Assert.True(HasErrorFor(Validate(request), nameof(BulkUpdateStatusRequest.ChangedBy)));
    }

    [Fact]
    public void ChangedBy_LongerThanTheColumn_IsInvalid()
    {
        var request = ValidRequest(Items(1));
        request.ChangedBy = new string('א', StatusHistory.ChangedByMaxLength + 1);

        Assert.True(HasErrorFor(Validate(request), nameof(BulkUpdateStatusRequest.ChangedBy)));
    }
}
