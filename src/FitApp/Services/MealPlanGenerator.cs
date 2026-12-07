using FitApp.Data;
using FitApp.Models;

namespace FitApp.Services;

public record MealPlanItem(MealType Meal, Food Food, double Grams);

/// <summary>Builds a simple ready meal plan from the food database, scaled to the user's calorie target.</summary>
public static class MealPlanGenerator
{
    private static readonly (MealType meal, string food, double grams)[] BaseDay =
    [
        (MealType.Breakfast, "Oats", 70), (MealType.Breakfast, "Milk (semi-skimmed)", 250),
        (MealType.Breakfast, "Banana", 120), (MealType.Breakfast, "Egg (whole)", 100),
        (MealType.Lunch, "Chicken breast (cooked)", 150), (MealType.Lunch, "White rice (cooked)", 200),
        (MealType.Lunch, "Broccoli", 150), (MealType.Lunch, "Olive oil", 10),
        (MealType.Dinner, "Salmon (cooked)", 150), (MealType.Dinner, "Sweet potato (baked)", 200),
        (MealType.Dinner, "Spinach", 80), (MealType.Dinner, "Tomato", 100),
        (MealType.Snacks, "Greek yogurt (plain)", 200), (MealType.Snacks, "Almonds", 25), (MealType.Snacks, "Apple", 150),
    ];

    public static List<MealPlanItem> Build(double targetKcal)
    {
        using var db = new AppDbContext();
        var foods = db.Foods.Where(f => !f.IsCustom).ToList().ToDictionary(f => f.NameEn);
        var items = BaseDay.Where(i => foods.ContainsKey(i.food)).Select(i => new MealPlanItem(i.meal, foods[i.food], i.grams)).ToList();
        double kcal = items.Sum(i => i.Food.Kcal * i.Grams / 100);
        double scale = kcal > 0 ? targetKcal / kcal : 1;
        return items.Select(i => i with { Grams = Math.Max(5, Math.Round(i.Grams * scale / 5) * 5) }).ToList();
    }
}
