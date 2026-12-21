using FluentValidation;
using QuickBite.Application.Common;
using QuickBite.Domain.Dishes;

namespace QuickBite.Application.Dishes;

/// <summary>
/// Field rules shared by the add and edit validators, built from the limits declared on <see cref="Dish"/>.
/// </summary>
internal static class DishRules
{
    public static IRuleBuilderOptions<T, string?> ValidDishName<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("Name is required.")
            .MaximumLength(Dish.NameMaxLength).WithMessage($"Name must be at most {Dish.NameMaxLength} characters.");

    public static IRuleBuilderOptions<T, string?> ValidDescription<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(Dish.DescriptionMaxLength)
            .WithMessage($"Description must be at most {Dish.DescriptionMaxLength} characters.");

    public static IRuleBuilderOptions<T, decimal?> ValidPrice<T>(this IRuleBuilderInitial<T, decimal?> rule) =>
        rule.Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("Price is required.")
            .Must(price => Dish.IsValidPrice(price!.Value)).WithMessage(Dish.PriceRuleMessage);

    public static IRuleBuilderOptions<T, string?> ValidCategory<T>(this IRuleBuilderInitial<T, string?> rule) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Category is required.")
            .Must(EnumNames.IsValid<DishCategory>).WithMessage(Dish.CategoryRuleMessage);
}
