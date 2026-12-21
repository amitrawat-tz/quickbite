using FluentValidation;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Common.Persistence;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Application.Restaurants.CreateRestaurant;

public sealed record CreateRestaurantCommand(string? Name, string? City);

internal sealed class CreateRestaurantCommandValidator : AbstractValidator<CreateRestaurantCommand>
{
    public CreateRestaurantCommandValidator()
    {
        RuleFor(c => c.Name)
            .Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("Name is required.")
            .MaximumLength(Restaurant.NameMaxLength).WithMessage($"Name must be at most {Restaurant.NameMaxLength} characters.");

        RuleFor(c => c.City)
            .Must(city => !string.IsNullOrWhiteSpace(city)).WithMessage("City is required.")
            .MaximumLength(Restaurant.CityMaxLength).WithMessage($"City must be at most {Restaurant.CityMaxLength} characters.");
    }
}

internal sealed class CreateRestaurantCommandHandler(
    IRestaurantRepository restaurants,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : ICommandHandler<CreateRestaurantCommand, RestaurantDto>
{
    public async Task<RestaurantDto> HandleAsync(CreateRestaurantCommand command, CancellationToken cancellationToken)
    {
        var restaurant = Restaurant.Create(command.Name, command.City, clock.GetUtcNow());

        restaurants.Add(restaurant);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return RestaurantDto.From(restaurant);
    }
}
