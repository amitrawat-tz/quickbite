using System.Globalization;
using FluentValidation.TestHelper;
using QuickBite.Application.Dishes.AddDish;
using QuickBite.Application.Dishes.BrowseMenu;
using QuickBite.Application.Dishes.SetDishAvailability;
using QuickBite.Application.Dishes.UpdateDish;

namespace QuickBite.UnitTests.Dishes;

public class DishValidatorTests
{
    private static readonly Guid RestaurantId = Guid.CreateVersion7();

    private readonly AddDishCommandValidator _add = new();
    private readonly UpdateDishCommandValidator _update = new();
    private readonly SetDishAvailabilityCommandValidator _availability = new();
    private readonly BrowseMenuQueryValidator _browse = new();

    private static AddDishCommand Add(
        string? name = "Paneer Tikka", string? description = null, decimal? price = 160m, string? category = "Starter") =>
        new(RestaurantId, name, description, price, category);

    [Fact]
    public void Add_ValidCommand_Passes()
    {
        _add.TestValidate(Add(description: new string('d', 500))).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(null, "Name is required.")]
    [InlineData("  ", "Name is required.")]
    public void Add_MissingName_Fails(string? name, string message)
    {
        _add.TestValidate(Add(name: name)).ShouldHaveValidationErrorFor(c => c.Name).WithErrorMessage(message);
    }

    [Fact]
    public void Add_NameOver100Characters_Fails()
    {
        _add.TestValidate(Add(name: new string('n', 101)))
            .ShouldHaveValidationErrorFor(c => c.Name).WithErrorMessage("Name must be at most 100 characters.");
    }

    [Fact]
    public void Add_DescriptionOver500Characters_Fails()
    {
        _add.TestValidate(Add(description: new string('d', 501)))
            .ShouldHaveValidationErrorFor(c => c.Description).WithErrorMessage("Description must be at most 500 characters.");
    }

    [Fact]
    public void Add_MissingPrice_Fails()
    {
        _add.TestValidate(Add(price: null)).ShouldHaveValidationErrorFor(c => c.Price).WithErrorMessage("Price is required.");
    }

    [Theory]
    [InlineData("-1", false)]
    [InlineData("0", false)]
    [InlineData("0.004", false)]
    [InlineData("0.005", true)]
    [InlineData("0.01", true)]
    [InlineData("10000", true)]
    [InlineData("10000.004", true)]
    [InlineData("10000.005", false)]
    [InlineData("10000.01", false)]
    public void Add_PriceBoundaries(string price, bool valid)
    {
        var result = _add.TestValidate(Add(price: decimal.Parse(price, CultureInfo.InvariantCulture)));

        if (valid)
        {
            result.ShouldNotHaveValidationErrorFor(c => c.Price);
        }
        else
        {
            result.ShouldHaveValidationErrorFor(c => c.Price).WithErrorMessage("Price must be greater than 0 and at most 10000.");
        }
    }

    [Theory]
    [InlineData(null, "Category is required.")]
    [InlineData("", "Category is required.")]
    [InlineData("Soup", "Category must be one of: Starter, MainCourse, Dessert, Beverage.")]
    [InlineData("1", "Category must be one of: Starter, MainCourse, Dessert, Beverage.")]
    public void Add_InvalidCategory_Fails(string? category, string message)
    {
        _add.TestValidate(Add(category: category)).ShouldHaveValidationErrorFor(c => c.Category).WithErrorMessage(message);
    }

    [Theory]
    [InlineData("maincourse")]
    [InlineData(" Dessert ")]
    [InlineData("BEVERAGE")]
    public void Add_CategoryInAnyCase_Passes(string category)
    {
        _add.TestValidate(Add(category: category)).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Update_UsesTheSameRules()
    {
        var result = _update.TestValidate(new UpdateDishCommand(RestaurantId, Guid.NewGuid(), "", new string('d', 501), 0m, "Soup"));

        result.ShouldHaveValidationErrorFor(c => c.Name);
        result.ShouldHaveValidationErrorFor(c => c.Description);
        result.ShouldHaveValidationErrorFor(c => c.Price);
        result.ShouldHaveValidationErrorFor(c => c.Category);
    }

    [Fact]
    public void Update_ValidCommand_Passes()
    {
        _update.TestValidate(new UpdateDishCommand(RestaurantId, Guid.NewGuid(), "Paneer Tikka", null, 99.999m, "Starter"))
            .ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Availability_MissingValue_Fails()
    {
        _availability.TestValidate(new SetDishAvailabilityCommand(RestaurantId, Guid.NewGuid(), null))
            .ShouldHaveValidationErrorFor(c => c.IsAvailable).WithErrorMessage("isAvailable is required.");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Availability_WithValue_Passes(bool isAvailable)
    {
        _availability.TestValidate(new SetDishAvailabilityCommand(RestaurantId, Guid.NewGuid(), isAvailable))
            .ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Browse_AllFiltersValid_Passes()
    {
        _browse.TestValidate(new BrowseMenuQuery(RestaurantId, "mainCourse", 250m, true, true, "PRICE", "desc"))
            .ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Browse_NoFilters_Passes()
    {
        _browse.TestValidate(new BrowseMenuQuery(RestaurantId)).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Browse_UnknownCategory_Fails()
    {
        _browse.TestValidate(new BrowseMenuQuery(RestaurantId, Category: "Soup"))
            .ShouldHaveValidationErrorFor(q => q.Category)
            .WithErrorMessage("Category must be one of: Starter, MainCourse, Dessert, Beverage.");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Browse_MaxPriceNotPositive_Fails(int maxPrice)
    {
        _browse.TestValidate(new BrowseMenuQuery(RestaurantId, MaxPrice: maxPrice))
            .ShouldHaveValidationErrorFor(q => q.MaxPrice).WithErrorMessage("maxPrice must be greater than 0.");
    }

    [Fact]
    public void Browse_UnknownSortField_Fails()
    {
        _browse.TestValidate(new BrowseMenuQuery(RestaurantId, SortBy: "rating"))
            .ShouldHaveValidationErrorFor(q => q.SortBy).WithErrorMessage("sortBy must be one of: name, price.");
    }

    [Fact]
    public void Browse_UnknownSortDirection_Fails()
    {
        _browse.TestValidate(new BrowseMenuQuery(RestaurantId, SortDirection: "down"))
            .ShouldHaveValidationErrorFor(q => q.SortDirection).WithErrorMessage("sortDirection must be one of: asc, desc.");
    }

    [Fact]
    public void Browse_InheritsPagingRules()
    {
        _browse.TestValidate(new BrowseMenuQuery(RestaurantId, Page: 0)).ShouldHaveValidationErrorFor(q => q.Page);
    }
}
