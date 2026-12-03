using System.ComponentModel.DataAnnotations;
using Application.Requests;
using Domain.Enums;

namespace Api.Tests.Requests;

public class RequestQueryParametersTests
{
    private static List<ValidationResult> Validate(RequestQueryParameters parameters)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(parameters, new ValidationContext(parameters), results, validateAllProperties: true);
        return results;
    }

    private static bool HasErrorFor(List<ValidationResult> results, string memberName) =>
        results.Any(result => result.MemberNames.Contains(memberName));

    [Fact]
    public void Defaults_AreValid_AndMatchTheContract()
    {
        var parameters = new RequestQueryParameters();

        Assert.Empty(Validate(parameters));
        Assert.Equal(1, parameters.Page);
        Assert.Equal(RequestQueryParameters.DefaultPageSize, parameters.PageSize);
        Assert.Equal(RequestSortField.CreatedAt, parameters.SortBy);
        Assert.Equal(SortDirection.Desc, parameters.SortDirection);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(RequestQueryParameters.MaxPageSize + 1)]
    public void PageSize_OutOfRange_IsInvalid(int pageSize)
    {
        var results = Validate(new RequestQueryParameters { PageSize = pageSize });

        Assert.True(HasErrorFor(results, nameof(RequestQueryParameters.PageSize)));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(RequestQueryParameters.MaxPageSize)]
    public void PageSize_AtLimits_IsValid(int pageSize)
    {
        Assert.Empty(Validate(new RequestQueryParameters { PageSize = pageSize }));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(RequestQueryParameters.MaxPage + 1)]
    [InlineData(int.MaxValue)]
    public void Page_OutOfRange_IsInvalid(int page)
    {
        var results = Validate(new RequestQueryParameters { Page = page });

        Assert.True(HasErrorFor(results, nameof(RequestQueryParameters.Page)));
    }

    [Fact]
    public void Page_AtMaximum_WithMaxPageSize_IsValid_AndSkipFitsInInt()
    {
        var parameters = new RequestQueryParameters
        {
            Page = RequestQueryParameters.MaxPage,
            PageSize = RequestQueryParameters.MaxPageSize
        };

        Assert.Empty(Validate(parameters));
        Assert.True((long)(parameters.Page - 1) * parameters.PageSize <= int.MaxValue);
    }

    [Fact]
    public void CreatedFrom_AfterCreatedTo_IsInvalid()
    {
        var results = Validate(new RequestQueryParameters
        {
            CreatedFrom = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc),
            CreatedTo = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        });

        Assert.True(HasErrorFor(results, nameof(RequestQueryParameters.CreatedFrom)));
    }

    [Fact]
    public void Status_OutsideEnum_IsInvalid()
    {
        var results = Validate(new RequestQueryParameters { Status = (RequestStatus)9 });

        Assert.True(HasErrorFor(results, nameof(RequestQueryParameters.Status)));
    }

    [Fact]
    public void OrganizationName_TooLong_IsInvalid()
    {
        var results = Validate(new RequestQueryParameters { OrganizationName = new string('א', 201) });

        Assert.True(HasErrorFor(results, nameof(RequestQueryParameters.OrganizationName)));
    }

    [Fact]
    public void AllParameters_Combined_AreValid()
    {
        var parameters = new RequestQueryParameters
        {
            Page = 3,
            PageSize = 50,
            Status = RequestStatus.InProgress,
            Priority = RequestPriority.High,
            OrganizationName = "אור מערכות",
            AssignedTo = "דוד כהן",
            CreatedFrom = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            CreatedTo = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc),
            Search = "חשבונית",
            SortBy = RequestSortField.Priority,
            SortDirection = SortDirection.Asc
        };

        Assert.Empty(Validate(parameters));
    }
}
