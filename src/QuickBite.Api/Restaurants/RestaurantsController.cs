using Microsoft.AspNetCore.Mvc;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Common.Paging;
using QuickBite.Application.Restaurants;
using QuickBite.Application.Restaurants.BrowseRestaurants;
using QuickBite.Application.Restaurants.CreateRestaurant;
using QuickBite.Application.Restaurants.GetRestaurantDetails;
using QuickBite.Application.Restaurants.SetRestaurantStatus;

namespace QuickBite.Api.Restaurants;

[ApiController]
[Route("api/restaurants")]
public sealed class RestaurantsController : ControllerBase
{
    /// <summary>Onboard a restaurant (US-01). It starts closed.</summary>
    [HttpPost]
    [ProducesResponseType<RestaurantDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RestaurantDto>> Create(
        CreateRestaurantRequest request,
        [FromServices] ICommandHandler<CreateRestaurantCommand, RestaurantDto> handler,
        CancellationToken cancellationToken)
    {
        var restaurant = await handler.HandleAsync(new CreateRestaurantCommand(request.Name, request.City), cancellationToken);

        return CreatedAtAction(nameof(GetById), new { restaurantId = restaurant.Id }, restaurant);
    }

    /// <summary>Browse restaurants with optional filters, sorting and paging (US-02).</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<RestaurantDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public Task<PagedResult<RestaurantDto>> Browse(
        [FromQuery] BrowseRestaurantsRequest request,
        [FromServices] IQueryHandler<BrowseRestaurantsQuery, PagedResult<RestaurantDto>> handler,
        CancellationToken cancellationToken) =>
        handler.HandleAsync(
            new BrowseRestaurantsQuery(request.City, request.IsOpen, request.SortBy, request.SortDirection, request.Page, request.PageSize),
            cancellationToken);

    /// <summary>View a restaurant, including how many dishes are available now (US-03).</summary>
    [HttpGet("{restaurantId:guid}")]
    [ProducesResponseType<RestaurantDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<RestaurantDetailsDto> GetById(
        Guid restaurantId,
        [FromServices] IQueryHandler<GetRestaurantDetailsQuery, RestaurantDetailsDto> handler,
        CancellationToken cancellationToken) =>
        handler.HandleAsync(new GetRestaurantDetailsQuery(restaurantId), cancellationToken);

    /// <summary>Open or close a restaurant (US-04). Repeating the current status changes nothing.</summary>
    [HttpPut("{restaurantId:guid}/status")]
    [ProducesResponseType<RestaurantDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<RestaurantDto> SetStatus(
        Guid restaurantId,
        SetRestaurantStatusRequest request,
        [FromServices] ICommandHandler<SetRestaurantStatusCommand, RestaurantDto> handler,
        CancellationToken cancellationToken) =>
        handler.HandleAsync(new SetRestaurantStatusCommand(restaurantId, request.IsOpen), cancellationToken);
}
