namespace Aklena.Domain.Catalog;

/// <summary>When a dish is usually eaten (D-87). One dish can have several: Breakfast | Dinner.</summary>
[Flags]
public enum MealTimes
{
    None = 0,
    Breakfast = 1,
    Lunch = 2,
    Dinner = 4
}
