using FluentValidation.TestHelper;
using QuickBite.Application.Restaurants.BrowseRestaurants;
using QuickBite.Application.Restaurants.CreateRestaurant;
using QuickBite.Application.Restaurants.SetRestaurantStatus;

namespace QuickBite.UnitTests.Restaurants;

public class RestaurantValidatorTests
{
    private readonly CreateRestaurantCommandValidator _create = new();
    private readonly BrowseRestaurantsQueryValidator _browse = new();
    private readonly SetRestaurantStatusCommandValidator _status = new();

    [Fact]
    public void Create_ValidCommand_Passes()
    {
        _create.TestValidate(new CreateRestaurantCommand("Saffron Table", "Bengaluru")).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_MissingName_Fails(string? name)
    {
        _create.TestValidate(new CreateRestaurantCommand(name, "Bengaluru"))
            .ShouldHaveValidationErrorFor(c => c.Name).WithErrorMessage("Name is required.");
    }

    [Fact]
    public void Create_NameOver100Characters_Fails()
    {
        _create.TestValidate(new CreateRestaurantCommand(new string('n', 101), "Bengaluru"))
            .ShouldHaveValidationErrorFor(c => c.Name).WithErrorMessage("Name must be at most 100 characters.");
    }

    [Fact]
    public void Create_NameOf100Characters_Passes()
    {
        _create.TestValidate(new CreateRestaurantCommand(new string('n', 100), "Bengaluru")).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(null, "City is required.")]
    [InlineData(" ", "City is required.")]
    public void Create_MissingCity_Fails(string? city, string message)
    {
        _create.TestValidate(new CreateRestaurantCommand("Saffron Table", city))
            .ShouldHaveValidationErrorFor(c => c.City).WithErrorMessage(message);
    }

    [Fact]
    public void Create_CityOver100Characters_Fails()
    {
        _create.TestValidate(new CreateRestaurantCommand("Saffron Table", new string('c', 101)))
            .ShouldHaveValidationErrorFor(c => c.City).WithErrorMessage("City must be at most 100 characters.");
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("name", "asc")]
    [InlineData("joinedAt", "DESC")]
    [InlineData("JOINEDAT", null)]
    public void Browse_KnownSort_Passes(string? sortBy, string? direction)
    {
        _browse.TestValidate(new BrowseRestaurantsQuery(SortBy: sortBy, SortDirection: direction)).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Browse_UnknownSortField_Fails()
    {
        _browse.TestValidate(new BrowseRestaurantsQuery(SortBy: "rating"))
            .ShouldHaveValidationErrorFor(q => q.SortBy).WithErrorMessage("sortBy must be one of: name, joinedAt.");
    }

    [Fact]
    public void Browse_UnknownSortDirection_Fails()
    {
        _browse.TestValidate(new BrowseRestaurantsQuery(SortDirection: "sideways"))
            .ShouldHaveValidationErrorFor(q => q.SortDirection).WithErrorMessage("sortDirection must be one of: asc, desc.");
    }

    [Fact]
    public void Browse_InheritsPagingRules()
    {
        _browse.TestValidate(new BrowseRestaurantsQuery(PageSize: 500)).ShouldHaveValidationErrorFor(q => q.PageSize);
    }

    [Fact]
    public void SetStatus_MissingIsOpen_Fails()
    {
        _status.TestValidate(new SetRestaurantStatusCommand(Guid.NewGuid(), null))
            .ShouldHaveValidationErrorFor(c => c.IsOpen).WithErrorMessage("isOpen is required.");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SetStatus_WithIsOpen_Passes(bool isOpen)
    {
        _status.TestValidate(new SetRestaurantStatusCommand(Guid.NewGuid(), isOpen)).ShouldNotHaveAnyValidationErrors();
    }
}
