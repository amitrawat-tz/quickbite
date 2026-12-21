using NSubstitute;
using QuickBite.Application.Common.Exceptions;
using QuickBite.Application.Common.Persistence;
using QuickBite.Application.Dishes.AddDish;
using QuickBite.Application.Dishes.SetDishAvailability;
using QuickBite.Application.Dishes.UpdateDish;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Restaurants;

namespace QuickBite.UnitTests.Dishes;

public class DishHandlerTests
{
    private static readonly Guid RestaurantId = Guid.CreateVersion7();

    private readonly IRestaurantRepository _restaurants = Substitute.For<IRestaurantRepository>();
    private readonly IDishRepository _dishes = Substitute.For<IDishRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Dish StoredDish(Guid? restaurantId = null)
    {
        var dish = Dish.Create(restaurantId ?? RestaurantId, "Paneer Tikka", null, 160m, DishCategory.Starter, isVegetarian: true);
        _dishes.GetByIdAsync(dish.Id, Ct).Returns(dish);
        return dish;
    }

    [Fact]
    public async Task Add_KnownRestaurant_AddsAvailableDishAndSaves()
    {
        _restaurants.ExistsAsync(RestaurantId, Ct).Returns(true);
        var handler = new AddDishCommandHandler(_restaurants, _dishes, _unitOfWork);

        var dto = await handler.HandleAsync(new AddDishCommand(RestaurantId, "Veg Biryani", " ", 249.999m, "maincourse"), Ct);

        dto.RestaurantId.ShouldBe(RestaurantId);
        dto.Description.ShouldBeNull();
        dto.Price.ShouldBe(250.00m);
        dto.Category.ShouldBe(DishCategory.MainCourse);
        dto.IsAvailable.ShouldBeTrue();
        _dishes.Received(1).Add(Arg.Is<Dish>(d => d.Id == dto.Id));
        await _unitOfWork.Received(1).SaveChangesAsync(Ct);
    }

    // A client written before the flag existed leaves it out: the dish is not vegetarian.
    [Theory]
    [InlineData(null, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task Add_VegetarianFlag_DefaultsToFalse(bool? sent, bool stored)
    {
        _restaurants.ExistsAsync(RestaurantId, Ct).Returns(true);
        var handler = new AddDishCommandHandler(_restaurants, _dishes, _unitOfWork);

        var dto = await handler.HandleAsync(new AddDishCommand(RestaurantId, "Dal", null, 200m, "MainCourse", sent), Ct);

        dto.IsVegetarian.ShouldBe(stored);
    }

    [Fact]
    public async Task Add_UnknownRestaurant_ThrowsNotFoundAndAddsNothing()
    {
        var handler = new AddDishCommandHandler(_restaurants, _dishes, _unitOfWork);

        var ex = await Should.ThrowAsync<NotFoundException>(
            () => handler.HandleAsync(new AddDishCommand(RestaurantId, "Veg Biryani", null, 100m, "MainCourse"), Ct));

        ex.Message.ShouldBe($"Restaurant '{RestaurantId}' was not found.");
        _dishes.DidNotReceive().Add(Arg.Any<Dish>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_ReplacesDetailsAndSaves()
    {
        var dish = StoredDish();
        var handler = new UpdateDishCommandHandler(_dishes, _unitOfWork);

        var dto = await handler.HandleAsync(
            new UpdateDishCommand(RestaurantId, dish.Id, "Paneer Tikka Platter", "For two", 299m, "MainCourse"), Ct);

        dto.Name.ShouldBe("Paneer Tikka Platter");
        dto.Description.ShouldBe("For two");
        dto.Price.ShouldBe(299.00m);
        dto.Category.ShouldBe(DishCategory.MainCourse);
        dish.Name.ShouldBe("Paneer Tikka Platter");
        await _unitOfWork.Received(1).SaveChangesAsync(Ct);
    }

    // Leaving the flag out of an edit keeps it, so an older client cannot clear what a newer one set.
    [Theory]
    [InlineData(null, true)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task Update_VegetarianFlag_IsKeptWhenLeftOut(bool? sent, bool stored)
    {
        var dish = StoredDish();
        var handler = new UpdateDishCommandHandler(_dishes, _unitOfWork);

        var dto = await handler.HandleAsync(
            new UpdateDishCommand(RestaurantId, dish.Id, "Paneer Tikka", null, 160m, "Starter", sent), Ct);

        dto.IsVegetarian.ShouldBe(stored);
        dish.IsVegetarian.ShouldBe(stored);
    }

    [Fact]
    public async Task Update_UnknownDish_ThrowsNotFound()
    {
        var dishId = Guid.NewGuid();
        var handler = new UpdateDishCommandHandler(_dishes, _unitOfWork);

        var ex = await Should.ThrowAsync<NotFoundException>(
            () => handler.HandleAsync(new UpdateDishCommand(RestaurantId, dishId, "Dal", null, 10m, "MainCourse"), Ct));

        ex.Message.ShouldBe($"Dish '{dishId}' was not found.");
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_DishOfAnotherRestaurant_ThrowsNotFoundAndLeavesItUnchanged()
    {
        var dish = StoredDish(restaurantId: Guid.CreateVersion7());
        var handler = new UpdateDishCommandHandler(_dishes, _unitOfWork);

        await Should.ThrowAsync<NotFoundException>(
            () => handler.HandleAsync(new UpdateDishCommand(RestaurantId, dish.Id, "Hijacked", null, 1m, "Dessert"), Ct));

        dish.Name.ShouldBe("Paneer Tikka");
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SetAvailability_ChangesStateAndSaves(bool isAvailable)
    {
        var dish = StoredDish();
        if (isAvailable)
        {
            dish.MarkUnavailable();
        }

        var handler = new SetDishAvailabilityCommandHandler(_dishes, _unitOfWork);

        var dto = await handler.HandleAsync(new SetDishAvailabilityCommand(RestaurantId, dish.Id, isAvailable), Ct);

        dto.IsAvailable.ShouldBe(isAvailable);
        dish.IsAvailable.ShouldBe(isAvailable);
        await _unitOfWork.Received(1).SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task SetAvailability_DishOfAnotherRestaurant_ThrowsNotFound()
    {
        var dish = StoredDish(restaurantId: Guid.CreateVersion7());
        var handler = new SetDishAvailabilityCommandHandler(_dishes, _unitOfWork);

        await Should.ThrowAsync<NotFoundException>(
            () => handler.HandleAsync(new SetDishAvailabilityCommand(RestaurantId, dish.Id, false), Ct));

        dish.IsAvailable.ShouldBeTrue();
    }
}
