using Microsoft.AspNetCore.Mvc;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Common.Paging;
using QuickBite.Application.Dishes;
using QuickBite.Application.Dishes.AddDish;
using QuickBite.Application.Dishes.BrowseMenu;
using QuickBite.Application.Dishes.GetDish;
using QuickBite.Application.Dishes.SetDishAvailability;
using QuickBite.Application.Dishes.UpdateDish;

namespace QuickBite.Api.Dishes;

/// <summary>A restaurant's menu. Dishes are always addressed through their restaurant.</summary>
[ApiController]
[Route("api/restaurants/{restaurantId:guid}/dishes")]
public sealed class DishesController : ControllerBase
{
    /// <summary>Add a dish to the menu (US-05). It is available straight away.</summary>
    [HttpPost]
    [ProducesResponseType<DishDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DishDto>> Add(
        Guid restaurantId,
        DishRequest request,
        [FromServices] ICommandHandler<AddDishCommand, DishDto> handler,
        CancellationToken cancellationToken)
    {
        var dish = await handler.HandleAsync(
            new AddDishCommand(restaurantId, request.Name, request.Description, request.Price, request.Category, request.IsVegetarian),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { restaurantId, dishId = dish.Id }, dish);
    }

    /// <summary>Browse the menu with optional filters, sorting and paging (US-08).</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<DishDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<PagedResult<DishDto>> Browse(
        Guid restaurantId,
        [FromQuery] BrowseMenuRequest request,
        [FromServices] IQueryHandler<BrowseMenuQuery, PagedResult<DishDto>> handler,
        CancellationToken cancellationToken) =>
        handler.HandleAsync(
            new BrowseMenuQuery(
                restaurantId,
                request.Category,
                request.MaxPrice,
                request.AvailableOnly,
                request.VegetarianOnly,
                request.SortBy,
                request.SortDirection,
                request.Page,
                request.PageSize),
            cancellationToken);

    /// <summary>View one dish.</summary>
    [HttpGet("{dishId:guid}")]
    [ProducesResponseType<DishDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<DishDto> GetById(
        Guid restaurantId,
        Guid dishId,
        [FromServices] IQueryHandler<GetDishQuery, DishDto> handler,
        CancellationToken cancellationToken) =>
        handler.HandleAsync(new GetDishQuery(restaurantId, dishId), cancellationToken);

    /// <summary>Replace a dish's name, description, price and category (US-06). Past orders keep their copy.</summary>
    [HttpPut("{dishId:guid}")]
    [ProducesResponseType<DishDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<DishDto> Update(
        Guid restaurantId,
        Guid dishId,
        DishRequest request,
        [FromServices] ICommandHandler<UpdateDishCommand, DishDto> handler,
        CancellationToken cancellationToken) =>
        handler.HandleAsync(
            new UpdateDishCommand(
                restaurantId, dishId, request.Name, request.Description, request.Price, request.Category, request.IsVegetarian),
            cancellationToken);

    /// <summary>Put a dish on or take it off sale (US-07). Repeating the current state changes nothing.</summary>
    [HttpPut("{dishId:guid}/availability")]
    [ProducesResponseType<DishDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<DishDto> SetAvailability(
        Guid restaurantId,
        Guid dishId,
        SetDishAvailabilityRequest request,
        [FromServices] ICommandHandler<SetDishAvailabilityCommand, DishDto> handler,
        CancellationToken cancellationToken) =>
        handler.HandleAsync(new SetDishAvailabilityCommand(restaurantId, dishId, request.IsAvailable), cancellationToken);
}
