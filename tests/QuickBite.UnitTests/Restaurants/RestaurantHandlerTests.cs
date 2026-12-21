using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using QuickBite.Application.Common.Exceptions;
using QuickBite.Application.Common.Persistence;
using QuickBite.Application.Restaurants.CreateRestaurant;
using QuickBite.Application.Restaurants.SetRestaurantStatus;
using QuickBite.Domain.Restaurants;

namespace QuickBite.UnitTests.Restaurants;

public class RestaurantHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 9, 30, 0, TimeSpan.Zero);

    private readonly IRestaurantRepository _restaurants = Substitute.For<IRestaurantRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly FakeTimeProvider _clock = new(Now);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_AddsClosedRestaurantAndSaves()
    {
        var handler = new CreateRestaurantCommandHandler(_restaurants, _unitOfWork, _clock);

        var dto = await handler.HandleAsync(new CreateRestaurantCommand(" Saffron Table ", "Bengaluru"), Ct);

        dto.Name.ShouldBe("Saffron Table");
        dto.City.ShouldBe("Bengaluru");
        dto.IsOpen.ShouldBeFalse();
        dto.JoinedAt.ShouldBe(Now);
        _restaurants.Received(1).Add(Arg.Is<Restaurant>(r => r.Id == dto.Id));
        await _unitOfWork.Received(1).SaveChangesAsync(Ct);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SetStatus_ChangesStatusAndSaves(bool isOpen)
    {
        var restaurant = Restaurant.Create("Saffron Table", "Bengaluru", Now);
        if (!isOpen)
        {
            restaurant.Open();
        }

        _restaurants.GetByIdAsync(restaurant.Id, Ct).Returns(restaurant);
        var handler = new SetRestaurantStatusCommandHandler(_restaurants, _unitOfWork);

        var dto = await handler.HandleAsync(new SetRestaurantStatusCommand(restaurant.Id, isOpen), Ct);

        dto.IsOpen.ShouldBe(isOpen);
        restaurant.IsOpen.ShouldBe(isOpen);
        await _unitOfWork.Received(1).SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task SetStatus_UnknownRestaurant_ThrowsNotFoundAndSavesNothing()
    {
        var id = Guid.NewGuid();
        var handler = new SetRestaurantStatusCommandHandler(_restaurants, _unitOfWork);

        var ex = await Should.ThrowAsync<NotFoundException>(() => handler.HandleAsync(new SetRestaurantStatusCommand(id, true), Ct));

        ex.Message.ShouldBe($"Restaurant '{id}' was not found.");
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
