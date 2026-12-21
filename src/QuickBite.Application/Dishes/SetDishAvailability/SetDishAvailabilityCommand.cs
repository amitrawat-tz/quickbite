using FluentValidation;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Common.Persistence;
using QuickBite.Domain.Dishes;

namespace QuickBite.Application.Dishes.SetDishAvailability;

public sealed record SetDishAvailabilityCommand(Guid RestaurantId, Guid DishId, bool? IsAvailable);

internal sealed class SetDishAvailabilityCommandValidator : AbstractValidator<SetDishAvailabilityCommand>
{
    public SetDishAvailabilityCommandValidator()
    {
        RuleFor(c => c.IsAvailable).NotNull().WithMessage("isAvailable is required.");
    }
}

internal sealed class SetDishAvailabilityCommandHandler(
    IDishRepository dishes,
    IUnitOfWork unitOfWork) : ICommandHandler<SetDishAvailabilityCommand, DishDto>
{
    public async Task<DishDto> HandleAsync(SetDishAvailabilityCommand command, CancellationToken cancellationToken)
    {
        var dish = await dishes.GetForRestaurantAsync(command.RestaurantId, command.DishId, cancellationToken);

        if (command.IsAvailable is true)
        {
            dish.MarkAvailable();
        }
        else
        {
            dish.MarkUnavailable();
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return DishDto.From(dish);
    }
}
