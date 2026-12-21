using FluentValidation;
using QuickBite.Application.Common;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Common.Persistence;
using QuickBite.Domain.Dishes;

namespace QuickBite.Application.Dishes.UpdateDish;

/// <summary>
/// A full replacement: a missing description clears it. The vegetarian flag is the exception: clients written
/// before it existed leave it out, and that must not clear a flag set by a newer client.
/// </summary>
public sealed record UpdateDishCommand(
    Guid RestaurantId,
    Guid DishId,
    string? Name,
    string? Description,
    decimal? Price,
    string? Category,
    bool? IsVegetarian = null);

internal sealed class UpdateDishCommandValidator : AbstractValidator<UpdateDishCommand>
{
    public UpdateDishCommandValidator()
    {
        RuleFor(c => c.Name).ValidDishName();
        RuleFor(c => c.Description).ValidDescription();
        RuleFor(c => c.Price).ValidPrice();
        RuleFor(c => c.Category).ValidCategory();
    }
}

internal sealed class UpdateDishCommandHandler(
    IDishRepository dishes,
    IUnitOfWork unitOfWork) : ICommandHandler<UpdateDishCommand, DishDto>
{
    public async Task<DishDto> HandleAsync(UpdateDishCommand command, CancellationToken cancellationToken)
    {
        var dish = await dishes.GetForRestaurantAsync(command.RestaurantId, command.DishId, cancellationToken);

        dish.UpdateDetails(
            command.Name,
            command.Description,
            command.Price.GetValueOrDefault(),
            EnumNames.Parse<DishCategory>(command.Category),
            command.IsVegetarian ?? dish.IsVegetarian);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return DishDto.From(dish);
    }
}
