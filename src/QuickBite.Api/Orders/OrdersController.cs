using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Common.Paging;
using QuickBite.Application.Orders;
using QuickBite.Application.Orders.AdvanceOrderStatus;
using QuickBite.Application.Orders.CancelOrder;
using QuickBite.Application.Orders.GetCustomerOrders;
using QuickBite.Application.Orders.GetOrderDetails;
using QuickBite.Application.Orders.GetRestaurantOrders;
using QuickBite.Application.Orders.PlaceOrder;

namespace QuickBite.Api.Orders;

[ApiController]
[Route("api/orders")]
public sealed class OrdersController : ControllerBase
{
    /// <summary>
    /// Place an order (US-10). The dish names and prices are copied into the order, and the delivery fee is
    /// added when the subtotal is below the free-delivery threshold.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<OrderDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<OrderDetailsDto>> Place(
        PlaceOrderRequest request,
        [FromServices] ICommandHandler<PlaceOrderCommand, OrderDetailsDto> handler,
        CancellationToken cancellationToken)
    {
        var order = await handler.HandleAsync(request.ToCommand(), cancellationToken);

        return CreatedAtAction(nameof(GetById), new { orderId = order.Id }, order);
    }

    /// <summary>View an order with its dishes and amounts (US-11).</summary>
    [HttpGet("{orderId:guid}")]
    [ProducesResponseType<OrderDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<OrderDetailsDto> GetById(
        Guid orderId,
        [FromServices] IQueryHandler<GetOrderDetailsQuery, OrderDetailsDto> handler,
        CancellationToken cancellationToken) =>
        handler.HandleAsync(new GetOrderDetailsQuery(orderId), cancellationToken);

    /// <summary>A customer's order history, newest first (US-12).</summary>
    [HttpGet("/api/customers/{customerId:guid}/orders")]
    [ProducesResponseType<PagedResult<OrderSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<PagedResult<OrderSummaryDto>> GetCustomerOrders(
        Guid customerId,
        [FromQuery] CustomerOrdersRequest request,
        [FromServices] IQueryHandler<GetCustomerOrdersQuery, PagedResult<OrderSummaryDto>> handler,
        CancellationToken cancellationToken) =>
        handler.HandleAsync(
            new GetCustomerOrdersQuery(customerId, request.Status, request.Page, request.PageSize),
            cancellationToken);

    /// <summary>
    /// A restaurant's incoming orders, newest first by default. Filter by status=Placed with sortDirection=asc
    /// for the kitchen's queue, oldest first.
    /// </summary>
    [HttpGet("/api/restaurants/{restaurantId:guid}/orders")]
    [ProducesResponseType<PagedResult<RestaurantOrderSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<PagedResult<RestaurantOrderSummaryDto>> GetRestaurantOrders(
        Guid restaurantId,
        [FromQuery] RestaurantOrdersRequest request,
        [FromServices] IQueryHandler<GetRestaurantOrdersQuery, PagedResult<RestaurantOrderSummaryDto>> handler,
        CancellationToken cancellationToken) =>
        handler.HandleAsync(
            new GetRestaurantOrdersQuery(restaurantId, request.Status, request.SortDirection, request.Page, request.PageSize),
            cancellationToken);

    /// <summary>Move an order to the next status (US-13). Skipping, going back and repeating give 409.</summary>
    [HttpPut("{orderId:guid}/status")]
    [ProducesResponseType<OrderStatusDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<OrderStatusDto> UpdateStatus(
        Guid orderId,
        UpdateOrderStatusRequest request,
        [FromServices] ICommandHandler<AdvanceOrderStatusCommand, OrderStatusDto> handler,
        CancellationToken cancellationToken) =>
        handler.HandleAsync(new AdvanceOrderStatusCommand(orderId, request.Status), cancellationToken);

    /// <summary>
    /// Cancel an order (US-14) with a reason (US-16). Only an order that is still Placed can be cancelled.
    /// </summary>
    [HttpPost("{orderId:guid}/cancel")]
    [ProducesResponseType<OrderStatusDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<OrderStatusDto> Cancel(
        Guid orderId,
        // A request without a body still reaches the validator and gets its "reason is required" message.
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CancelOrderRequest? request,
        [FromServices] ICommandHandler<CancelOrderCommand, OrderStatusDto> handler,
        CancellationToken cancellationToken) =>
        handler.HandleAsync(new CancelOrderCommand(orderId, request?.Reason), cancellationToken);
}
