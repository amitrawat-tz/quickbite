using System.Globalization;
using QuickBite.Domain.Common;
using QuickBite.Domain.Dishes;

namespace QuickBite.UnitTests.Dishes;

public class DishTests
{
    private static readonly Guid RestaurantId = Guid.CreateVersion7();

    private static Dish NewDish() =>
        Dish.Create(RestaurantId, "Paneer Tikka", "Grilled cottage cheese", 160m, DishCategory.Starter, isVegetarian: true);

    [Fact]
    public void Create_SetsAllFields()
    {
        var dish = Dish.Create(RestaurantId, " Paneer Tikka ", " Grilled cottage cheese ", 160m, DishCategory.Starter, isVegetarian: true);

        dish.Id.ShouldNotBe(Guid.Empty);
        dish.RestaurantId.ShouldBe(RestaurantId);
        dish.Name.ShouldBe("Paneer Tikka");
        dish.Description.ShouldBe("Grilled cottage cheese");
        dish.Price.ShouldBe(Money.Of(160m));
        dish.Category.ShouldBe(DishCategory.Starter);
        dish.IsVegetarian.ShouldBeTrue();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Create_StoresTheVegetarianFlag(bool isVegetarian)
    {
        Dish.Create(RestaurantId, "Dal", null, 200m, DishCategory.MainCourse, isVegetarian).IsVegetarian.ShouldBe(isVegetarian);
    }

    [Fact]
    public void Create_IsAvailableByDefault()
    {
        NewDish().IsAvailable.ShouldBeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Create_BlankDescription_IsStoredAsNull(string? description)
    {
        Dish.Create(RestaurantId, "Masala Chai", description, 40m, DishCategory.Beverage, isVegetarian: true).Description.ShouldBeNull();
    }

    [Theory]
    [InlineData("99.999", "100.00")]
    [InlineData("0.005", "0.01")]
    [InlineData("10000.004", "10000.00")]
    [InlineData("249.99", "249.99")]
    public void Create_RoundsPriceToTwoDecimals(string price, string stored)
    {
        Dish.Create(RestaurantId, "Veg Biryani", null, decimal.Parse(price, CultureInfo.InvariantCulture), DishCategory.MainCourse, isVegetarian: true)
            .Price.ToString().ShouldBe(stored);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("0.004")]
    [InlineData("10000.005")]
    [InlineData("10000.01")]
    public void Create_PriceOutOfRange_Throws(string price)
    {
        var ex = Should.Throw<DomainValidationException>(
            () => Dish.Create(RestaurantId, "Veg Biryani", null, decimal.Parse(price, CultureInfo.InvariantCulture), DishCategory.MainCourse, isVegetarian: true));

        ex.Field.ShouldBe("Price");
        ex.Message.ShouldBe("Price must be greater than 0 and at most 10000.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Create_InvalidName_Throws(string? name)
    {
        Should.Throw<DomainValidationException>(() => Dish.Create(RestaurantId, name, null, 10m, DishCategory.Starter, isVegetarian: false))
            .Field.ShouldBe("Name");
    }

    [Fact]
    public void Create_NameTooLong_Throws()
    {
        Should.Throw<DomainValidationException>(
            () => Dish.Create(RestaurantId, new string('n', 101), null, 10m, DishCategory.Starter, isVegetarian: false)).Field.ShouldBe("Name");
    }

    [Fact]
    public void Create_DescriptionTooLong_Throws()
    {
        Should.Throw<DomainValidationException>(
            () => Dish.Create(RestaurantId, "Dal", new string('d', 501), 10m, DishCategory.MainCourse, isVegetarian: true)).Field.ShouldBe("Description");
    }

    [Fact]
    public void Create_UndefinedCategory_Throws()
    {
        var ex = Should.Throw<DomainValidationException>(() => Dish.Create(RestaurantId, "Dal", null, 10m, (DishCategory)42, isVegetarian: true));

        ex.Field.ShouldBe("Category");
        ex.Message.ShouldBe("Category must be one of: Starter, MainCourse, Dessert, Beverage.");
    }

    [Fact]
    public void UpdateDetails_ReplacesValues()
    {
        var dish = NewDish();

        dish.UpdateDetails("Paneer Tikka Platter", null, 199.5m, DishCategory.MainCourse, isVegetarian: true);

        dish.Name.ShouldBe("Paneer Tikka Platter");
        dish.Description.ShouldBeNull();
        dish.Price.Amount.ShouldBe(199.50m);
        dish.Category.ShouldBe(DishCategory.MainCourse);
    }

    [Fact]
    public void UpdateDetails_ReplacesTheVegetarianFlag()
    {
        var dish = NewDish();

        dish.UpdateDetails("Paneer Tikka", null, 160m, DishCategory.Starter, isVegetarian: false);

        dish.IsVegetarian.ShouldBeFalse();
    }

    [Theory]
    [InlineData("", 100)]
    [InlineData("Paneer Tikka Platter", 0)]
    public void UpdateDetails_InvalidValue_ThrowsAndLeavesDishUnchanged(string name, int price)
    {
        var dish = NewDish();

        Should.Throw<DomainValidationException>(() => dish.UpdateDetails(name, "changed", price, DishCategory.Dessert, isVegetarian: false));

        dish.Name.ShouldBe("Paneer Tikka");
        dish.Description.ShouldBe("Grilled cottage cheese");
        dish.Price.Amount.ShouldBe(160m);
        dish.Category.ShouldBe(DishCategory.Starter);
        dish.IsVegetarian.ShouldBeTrue();
    }

    [Fact]
    public void UpdateDetails_UndefinedCategory_LeavesDishUnchanged()
    {
        var dish = NewDish();

        Should.Throw<DomainValidationException>(() => dish.UpdateDetails("New name", null, 10m, (DishCategory)(-1), isVegetarian: false));

        dish.Name.ShouldBe("Paneer Tikka");
    }

    [Fact]
    public void Availability_TogglesAndIsIdempotent()
    {
        var dish = NewDish();

        dish.MarkUnavailable();
        dish.MarkUnavailable();
        dish.IsAvailable.ShouldBeFalse();

        dish.MarkAvailable();
        dish.MarkAvailable();
        dish.IsAvailable.ShouldBeTrue();
    }

    [Fact]
    public void BelongsTo_ComparesRestaurantId()
    {
        var dish = NewDish();

        dish.BelongsTo(RestaurantId).ShouldBeTrue();
        dish.BelongsTo(Guid.CreateVersion7()).ShouldBeFalse();
    }

    [Theory]
    [InlineData("0.005", true)]
    [InlineData("0.004", false)]
    [InlineData("10000.004", true)]
    [InlineData("10000.005", false)]
    public void IsValidPrice_JudgesTheRoundedValue(string price, bool expected)
    {
        Dish.IsValidPrice(decimal.Parse(price, CultureInfo.InvariantCulture)).ShouldBe(expected);
    }
}
