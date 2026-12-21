using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using QuickBite.Application.Common.Exceptions;
using QuickBite.Application.Common.Persistence;
using QuickBite.Application.Orders;
using QuickBite.Application.Orders.AdvanceOrderStatus;
using QuickBite.Application.Orders.CancelOrder;
using QuickBite.Application.Orders.PlaceOrder;
using QuickBite.Domain.Common;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.UnitTests.Orders;

public class OrderHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    private readonly ICustomerRepository _customers = Substitute.For<ICustomerRepository>();
    private readonly IRestaurantRepository _restaurants = Substitute.For<IRestaurantRepository>();
    private readonly IDishRepository _dishes = Substitute.For<IDishRepository>();
    private readonly IOrderRepository _orders = Substitute.For<IOrderRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly FakeTimeProvider _clock = new(Now);

    private readonly Customer _customer = Customer.SignUp("Priya Sharma", Email.Create("priya@example.com"), PhoneNumber.Create("9876543210"), Now);
    private readonly Restaurant _restaurant = Restaurant.Create("Saffron Table", "Bengaluru", Now);
    private readonly Dish _dish;

    public OrderHandlerTests()
    {
        _restaurant.Open();
        _dish = Dish.Create(_restaurant.Id, "Paneer Tikka", null, 160m, DishCategory.Starter, isVegetarian: true);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private PlaceOrderCommandHandler PlaceHandler(FakeLogger<PlaceOrderCommandHandler> logger, DeliveryFeeOptions? fees = null) =>
        new(_customers, _restaurants, _dishes, _orders, _unitOfWork, Options.Create(fees ?? new DeliveryFeeOptions()), _clock, logger);

    private PlaceOrderCommand OneTikkaOrder(int quantity = 2) =>
        new(_customer.Id, _restaurant.Id, [new PlaceOrderItem(_dish.Id, quantity)]);

    private Order StoredOrder()
    {
        var order = Order.Place(_customer.Id, _restaurant, [new OrderItem(_dish.Id, 1)], [_dish],
            new DeliveryFeePolicy(Money.Of(40m), Money.Of(500m)), Now.AddHours(-1));
        _orders.GetByIdAsync(order.Id, Ct).Returns(order);
        return order;
    }

    [Fact]
    public async Task Place_Valid_SavesOnceLogsAndReturnsDetails()
    {
        _customers.GetByIdAsync(_customer.Id, Ct).Returns(_customer);
        _restaurants.GetByIdAsync(_restaurant.Id, Ct).Returns(_restaurant);
        _dishes.GetByIdsAsync(Arg.Is<IReadOnlyCollection<Guid>>(ids => ids.Single() == _dish.Id), Ct).Returns([_dish]);
        var logger = new FakeLogger<PlaceOrderCommandHandler>();

        var dto = await PlaceHandler(logger).HandleAsync(OneTikkaOrder(), Ct);

        dto.Status.ShouldBe(OrderStatus.Placed);
        dto.RestaurantName.ShouldBe("Saffron Table");
        dto.CustomerName.ShouldBe("Priya Sharma");
        dto.PlacedAt.ShouldBe(Now);
        dto.Lines.ShouldBe([new OrderLineDto(_dish.Id, "Paneer Tikka", 160.00m, 2, 320.00m)]);
        (dto.Subtotal, dto.DeliveryFee, dto.Total).ShouldBe((320.00m, 40.00m, 360.00m));
        _orders.Received(1).Add(Arg.Is<Order>(o => o.Id == dto.Id));
        await _unitOfWork.Received(1).SaveChangesAsync(Ct);

        var entry = logger.LatestRecord;
        entry.Id.Id.ShouldBe(4000);
        entry.Level.ShouldBe(LogLevel.Information);
        entry.Message.ShouldBe($"Order {dto.Id} placed by customer {_customer.Id} at restaurant {_restaurant.Id} with 1 dishes, total 360.00");
    }

    [Fact]
    public async Task Place_UsesTheConfiguredFees()
    {
        _customers.GetByIdAsync(_customer.Id, Ct).Returns(_customer);
        _restaurants.GetByIdAsync(_restaurant.Id, Ct).Returns(_restaurant);
        _dishes.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Ct).Returns([_dish]);

        var dto = await PlaceHandler(new FakeLogger<PlaceOrderCommandHandler>(), new DeliveryFeeOptions { Fee = 25m, FreeDeliveryThreshold = 1000m })
            .HandleAsync(OneTikkaOrder(quantity: 5), Ct);

        (dto.Subtotal, dto.DeliveryFee, dto.Total).ShouldBe((800.00m, 25.00m, 825.00m));
    }

    [Fact]
    public async Task Place_UnknownCustomer_ThrowsNotFoundAndSavesNothing()
    {
        _restaurants.GetByIdAsync(_restaurant.Id, Ct).Returns(_restaurant);
        var logger = new FakeLogger<PlaceOrderCommandHandler>();

        var ex = await Should.ThrowAsync<NotFoundException>(() => PlaceHandler(logger).HandleAsync(OneTikkaOrder(), Ct));

        ex.Message.ShouldBe($"Customer '{_customer.Id}' was not found.");
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        logger.Collector.Count.ShouldBe(0);
    }

    [Fact]
    public async Task Place_UnknownRestaurant_ThrowsNotFound()
    {
        _customers.GetByIdAsync(_customer.Id, Ct).Returns(_customer);

        var ex = await Should.ThrowAsync<NotFoundException>(
            () => PlaceHandler(new FakeLogger<PlaceOrderCommandHandler>()).HandleAsync(OneTikkaOrder(), Ct));

        ex.Message.ShouldBe($"Restaurant '{_restaurant.Id}' was not found.");
        _orders.DidNotReceive().Add(Arg.Any<Order>());
    }

    [Fact]
    public async Task Place_RuleBroken_SavesNothingAndLogsNothing()
    {
        _customers.GetByIdAsync(_customer.Id, Ct).Returns(_customer);
        _restaurants.GetByIdAsync(_restaurant.Id, Ct).Returns(_restaurant);
        _dishes.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Ct).Returns([]);
        var logger = new FakeLogger<PlaceOrderCommandHandler>();

        await Should.ThrowAsync<DishesNotOrderableException>(() => PlaceHandler(logger).HandleAsync(OneTikkaOrder(), Ct));

        _orders.DidNotReceive().Add(Arg.Any<Order>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        logger.Collector.Count.ShouldBe(0);
    }

    [Fact]
    public async Task Advance_Valid_ChangesStatusSavesAndLogs()
    {
        var order = StoredOrder();
        var logger = new FakeLogger<AdvanceOrderStatusCommandHandler>();
        var handler = new AdvanceOrderStatusCommandHandler(_orders, _unitOfWork, _clock, logger);

        var dto = await handler.HandleAsync(new AdvanceOrderStatusCommand(order.Id, "preparing"), Ct);

        dto.ShouldBe(new OrderStatusDto(order.Id, OrderStatus.Preparing, Now));
        await _unitOfWork.Received(1).SaveChangesAsync(Ct);
        logger.LatestRecord.Id.Id.ShouldBe(4001);
        logger.LatestRecord.Message.ShouldBe($"Order {order.Id} status changed from Placed to Preparing");
    }

    [Fact]
    public async Task Advance_InvalidMove_ThrowsAndSavesNothing()
    {
        var order = StoredOrder();
        var logger = new FakeLogger<AdvanceOrderStatusCommandHandler>();
        var handler = new AdvanceOrderStatusCommandHandler(_orders, _unitOfWork, _clock, logger);

        await Should.ThrowAsync<InvalidOrderStatusTransitionException>(
            () => handler.HandleAsync(new AdvanceOrderStatusCommand(order.Id, "Delivered"), Ct));

        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        logger.Collector.Count.ShouldBe(0);
    }

    [Fact]
    public async Task Advance_UnknownOrder_ThrowsNotFound()
    {
        var orderId = Guid.NewGuid();
        var handler = new AdvanceOrderStatusCommandHandler(_orders, _unitOfWork, _clock, new FakeLogger<AdvanceOrderStatusCommandHandler>());

        var ex = await Should.ThrowAsync<NotFoundException>(() => handler.HandleAsync(new AdvanceOrderStatusCommand(orderId, "Preparing"), Ct));

        ex.Message.ShouldBe($"Order '{orderId}' was not found.");
    }

    [Fact]
    public async Task Cancel_Placed_CancelsSavesAndLogs()
    {
        var order = StoredOrder();
        var logger = new FakeLogger<CancelOrderCommandHandler>();
        var handler = new CancelOrderCommandHandler(_orders, _unitOfWork, _clock, logger);

        var dto = await handler.HandleAsync(new CancelOrderCommand(order.Id, "Ordered by mistake"), Ct);

        dto.ShouldBe(new OrderStatusDto(order.Id, OrderStatus.Cancelled, Now));
        await _unitOfWork.Received(1).SaveChangesAsync(Ct);
        logger.LatestRecord.Id.Id.ShouldBe(4001);
        logger.LatestRecord.Message.ShouldBe($"Order {order.Id} status changed from Placed to Cancelled");
    }

    [Fact]
    public async Task Cancel_UnknownOrder_ThrowsNotFound()
    {
        var handler = new CancelOrderCommandHandler(_orders, _unitOfWork, _clock, new FakeLogger<CancelOrderCommandHandler>());

        await Should.ThrowAsync<NotFoundException>(() => handler.HandleAsync(new CancelOrderCommand(Guid.NewGuid(), "Ordered by mistake"), Ct));
    }
}
