using DomusMind.Domain.Abstractions;

namespace DomusMind.Domain.MealPlanning.ValueObjects;

internal readonly record struct MealPlanId(Guid Value) : IAggregateIdentifier
{
    public static MealPlanId New() => new(Guid.NewGuid());
    public static MealPlanId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}