using FluentValidation;
using QuickBite.Application.Common.Exceptions;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Common.Persistence;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Application.Restaurants.SetRestaurantStatus;

/// <remarks>
/// <see cref="IsOpen"/> is nullable so a request that leaves it out is rejected, instead of quietly
/// meaning "closed".
/// </remarks>
public sealed record SetRestaurantStatusCommand(Guid RestaurantId, bool? IsOpen);

internal sealed class SetRestaurantStatusCommandValidator : AbstractValidator<SetRestaurantStatusCommand>
{
    public SetRestaurantStatusCommandValidator()
    {
        RuleFor(c => c.IsOpen).NotNull().WithMessage("isOpen is required.");
    }
}

internal sealed class SetRestaurantStatusCommandHandler(
    IRestaurantRepository restaurants,
    IUnitOfWork unitOfWork) : ICommandHandler<SetRestaurantStatusCommand, RestaurantDto>
{
    public async Task<RestaurantDto> HandleAsync(SetRestaurantStatusCommand command, CancellationToken cancellationToken)
    {
        var restaurant = await restaurants.GetByIdAsync(command.RestaurantId, cancellationToken)
            ?? throw NotFoundException.For<Restaurant>(command.RestaurantId);

        if (command.IsOpen is true)
        {
            restaurant.Open();
        }
        else
        {
            restaurant.Close();
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return RestaurantDto.From(restaurant);
    }
}
