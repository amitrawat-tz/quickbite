using QuickBite.Domain.Common;

namespace QuickBite.Domain.Orders;

public sealed class DishesNotOrderableException(string restaurantName, IReadOnlyList<UnorderableDish> problemDishes)
    : BusinessRuleViolationException($"{problemDishes.Count} of the requested dishes cannot be ordered from {restaurantName}.")
{
    public IReadOnlyList<UnorderableDish> ProblemDishes { get; } = problemDishes;

    public override string Title => "Some dishes cannot be ordered.";

    public override IReadOnlyDictionary<string, object?> Extensions =>
        new Dictionary<string, object?> { ["problemDishes"] = ProblemDishes };
}
