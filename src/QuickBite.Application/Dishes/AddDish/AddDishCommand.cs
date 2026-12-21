using FluentValidation;
using QuickBite.Application.Common;
using QuickBite.Application.Common.Exceptions;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Common.Persistence;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Application.Dishes.AddDish;

/// <param name="IsVegetarian">Optional for clients written before it existed: a missing value means not vegetarian.</param>
public sealed record AddDishCommand(
    Guid RestaurantId,
    string? Name,
    string? Description,
    decimal? Price,
    string? Category,
    bool? IsVegetarian = null);

internal sealed class AddDishCommandValidator : AbstractValidator<AddDishCommand>
{
    public AddDishCommandValidator()
    {
        RuleFor(c => c.Name).ValidDishName();
        RuleFor(c => c.Description).ValidDescription();
        RuleFor(c => c.Price).ValidPrice();
        RuleFor(c => c.Category).ValidCategory();
    }
}

internal sealed class AddDishCommandHandler(
    IRestaurantRepository restaurants,
    IDishRepository dishes,
    IUnitOfWork unitOfWork) : ICommandHandler<AddDishCommand, DishDto>
{
    public async Task<DishDto> HandleAsync(AddDishCommand command, CancellationToken cancellationToken)
    {
        if (!await restaurants.ExistsAsync(command.RestaurantId, cancellationToken))
        {
            throw NotFoundException.For<Restaurant>(command.RestaurantId);
        }

        var dish = Dish.Create(
            command.RestaurantId,
            command.Name,
            command.Description,
            command.Price.GetValueOrDefault(),
            EnumNames.Parse<DishCategory>(command.Category),
            command.IsVegetarian ?? false);

        dishes.Add(dish);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return DishDto.From(dish);
    }
}
