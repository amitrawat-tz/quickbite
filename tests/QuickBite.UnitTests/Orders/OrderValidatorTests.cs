using FluentValidation.TestHelper;
using QuickBite.Application.Orders.AdvanceOrderStatus;
using QuickBite.Application.Orders.CancelOrder;
using QuickBite.Application.Orders.GetCustomerOrders;
using QuickBite.Application.Orders.GetRestaurantOrders;
using QuickBite.Application.Orders.PlaceOrder;

namespace QuickBite.UnitTests.Orders;

public class OrderValidatorTests
{
    private const string StatusMessage = "Status must be one of: Placed, Preparing, OutForDelivery, Delivered, Cancelled.";

    private readonly PlaceOrderCommandValidator _place = new();
    private readonly AdvanceOrderStatusCommandValidator _advance = new();
    private readonly CancelOrderCommandValidator _cancel = new();
    private readonly GetCustomerOrdersQueryValidator _history = new();
    private readonly GetRestaurantOrdersQueryValidator _restaurantOrders = new();

    private static PlaceOrderCommand Place(params PlaceOrderItem[] items) => new(Guid.NewGuid(), Guid.NewGuid(), items);

    private static PlaceOrderItem Item(int quantity = 1) => new(Guid.NewGuid(), quantity);

    [Fact]
    public void Place_ValidCommand_Passes()
    {
        _place.TestValidate(Place(Item(1), Item(10))).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Place_TwentyDishes_Passes()
    {
        _place.TestValidate(Place([.. Enumerable.Range(0, 20).Select(_ => Item())])).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Place_MissingIds_Fail()
    {
        var result = _place.TestValidate(new PlaceOrderCommand(Guid.Empty, Guid.Empty, [Item()]));

        result.ShouldHaveValidationErrorFor(c => c.CustomerId).WithErrorMessage("Customer id is required.");
        result.ShouldHaveValidationErrorFor(c => c.RestaurantId).WithErrorMessage("Restaurant id is required.");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public void Place_ItemCountOutOfRange_Fails(int count)
    {
        _place.TestValidate(Place([.. Enumerable.Range(0, count).Select(_ => Item())]))
            .ShouldHaveValidationErrorFor(c => c.Items)
            .WithErrorMessage("An order must contain between 1 and 20 different dishes.");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    [InlineData(-1)]
    public void Place_QuantityOutOfRange_Fails(int quantity)
    {
        _place.TestValidate(Place(Item(), Item(quantity)))
            .ShouldHaveValidationErrorFor("Items[1].Quantity")
            .WithErrorMessage("Quantity must be between 1 and 10.");
    }

    [Fact]
    public void Place_MissingDishId_Fails()
    {
        _place.TestValidate(Place(new PlaceOrderItem(Guid.Empty, 1)))
            .ShouldHaveValidationErrorFor("Items[0].DishId")
            .WithErrorMessage("Dish id is required.");
    }

    [Fact]
    public void Place_DuplicateDish_Fails()
    {
        var dishId = Guid.NewGuid();

        _place.TestValidate(Place(new PlaceOrderItem(dishId, 1), new PlaceOrderItem(dishId, 3)))
            .ShouldHaveValidationErrorFor(c => c.Items)
            .WithErrorMessage("Each dish can appear only once; increase its quantity instead.");
    }

    [Theory]
    [InlineData("Preparing")]
    [InlineData("outForDelivery")]
    [InlineData("Cancelled")]
    public void Advance_AnyStatusName_Passes(string status)
    {
        // Whether the move is allowed is the order's decision (409), not the validator's.
        _advance.TestValidate(new AdvanceOrderStatusCommand(Guid.NewGuid(), status)).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Shipped")]
    [InlineData("1")]
    public void Advance_MissingOrUnknownStatus_Fails(string? status)
    {
        _advance.TestValidate(new AdvanceOrderStatusCommand(Guid.NewGuid(), status))
            .ShouldHaveValidationErrorFor(c => c.Status).WithErrorMessage(StatusMessage);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("delivered")]
    public void History_NoStatusOrKnownStatus_Passes(string? status)
    {
        _history.TestValidate(new GetCustomerOrdersQuery(Guid.NewGuid(), status)).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void History_UnknownStatus_Fails()
    {
        _history.TestValidate(new GetCustomerOrdersQuery(Guid.NewGuid(), "Lost"))
            .ShouldHaveValidationErrorFor(q => q.Status).WithErrorMessage(StatusMessage);
    }

    [Fact]
    public void History_InheritsPagingRules()
    {
        _history.TestValidate(new GetCustomerOrdersQuery(Guid.NewGuid(), PageSize: 101)).ShouldHaveValidationErrorFor(q => q.PageSize);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Cancel_MissingOrBlankReason_Fails(string? reason)
    {
        _cancel.TestValidate(new CancelOrderCommand(Guid.NewGuid(), reason))
            .ShouldHaveValidationErrorFor(c => c.Reason)
            .WithErrorMessage("Cancellation reason is required.")
            .Only();
    }

    [Fact]
    public void Cancel_ReasonOver250Characters_Fails()
    {
        _cancel.TestValidate(new CancelOrderCommand(Guid.NewGuid(), new string('r', 251)))
            .ShouldHaveValidationErrorFor(c => c.Reason)
            .WithErrorMessage("Cancellation reason must be at most 250 characters.");
    }

    // The limit applies to the trimmed text, the same text the order stores.
    [Fact]
    public void Cancel_ReasonOf250Characters_Passes()
    {
        _cancel.TestValidate(new CancelOrderCommand(Guid.NewGuid(), $"  {new string('r', 250)}  "))
            .ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("placed", "asc")]
    [InlineData("OutForDelivery", "DESC")]
    public void RestaurantOrders_ValidQuery_Passes(string? status, string? sortDirection)
    {
        _restaurantOrders.TestValidate(new GetRestaurantOrdersQuery(Guid.NewGuid(), status, sortDirection))
            .ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void RestaurantOrders_UnknownStatus_Fails()
    {
        _restaurantOrders.TestValidate(new GetRestaurantOrdersQuery(Guid.NewGuid(), "Lost"))
            .ShouldHaveValidationErrorFor(q => q.Status).WithErrorMessage(StatusMessage);
    }

    [Fact]
    public void RestaurantOrders_UnknownSortDirection_Fails()
    {
        _restaurantOrders.TestValidate(new GetRestaurantOrdersQuery(Guid.NewGuid(), SortDirection: "oldest"))
            .ShouldHaveValidationErrorFor(q => q.SortDirection).WithErrorMessage("sortDirection must be one of: asc, desc.");
    }

    [Fact]
    public void RestaurantOrders_InheritsPagingRules()
    {
        _restaurantOrders.TestValidate(new GetRestaurantOrdersQuery(Guid.NewGuid(), Page: 0)).ShouldHaveValidationErrorFor(q => q.Page);
    }
}
