using FluentValidation.TestHelper;
using QuickBite.Application.Customers.BrowseCustomers;

namespace QuickBite.UnitTests.Customers;

public class BrowseCustomersValidatorTests
{
    private readonly BrowseCustomersQueryValidator _validator = new();

    [Theory]
    [InlineData(null, null, null, null)]
    [InlineData("", "", "", "")]
    [InlineData("priya", "Priya@Example.com", "joinedAt", "DESC")]
    [InlineData("rahul", null, "NAME", "asc")]
    public void ValidQuery_Passes(string? name, string? email, string? sortBy, string? sortDirection)
    {
        _validator.TestValidate(new BrowseCustomersQuery(name, email, sortBy, sortDirection)).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void NameOf100Characters_Passes()
    {
        _validator.TestValidate(new BrowseCustomersQuery(Name: new string('p', 100))).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void NameTooLong_Fails()
    {
        _validator.TestValidate(new BrowseCustomersQuery(Name: new string('p', 101)))
            .ShouldHaveValidationErrorFor(q => q.Name).WithErrorMessage("name must be at most 100 characters.");
    }

    [Theory]
    [InlineData("priya")]
    [InlineData("priya@example")]
    public void InvalidEmail_Fails(string email)
    {
        _validator.TestValidate(new BrowseCustomersQuery(Email: email))
            .ShouldHaveValidationErrorFor(q => q.Email).WithErrorMessage("Email must be a valid email address.");
    }

    [Fact]
    public void UnknownSortField_Fails()
    {
        _validator.TestValidate(new BrowseCustomersQuery(SortBy: "phone"))
            .ShouldHaveValidationErrorFor(q => q.SortBy).WithErrorMessage("sortBy must be one of: name, joinedAt.");
    }

    [Fact]
    public void UnknownSortDirection_Fails()
    {
        _validator.TestValidate(new BrowseCustomersQuery(SortDirection: "up"))
            .ShouldHaveValidationErrorFor(q => q.SortDirection).WithErrorMessage("sortDirection must be one of: asc, desc.");
    }

    [Fact]
    public void InheritsPagingRules()
    {
        _validator.TestValidate(new BrowseCustomersQuery(PageSize: 101)).ShouldHaveValidationErrorFor(q => q.PageSize);
    }
}
