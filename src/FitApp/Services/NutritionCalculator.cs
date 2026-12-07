using FitApp.Models;

namespace FitApp.Services;

public record DailyTargets(double Bmr, double Tdee, double Kcal, double Protein, double Carbs, double Fat, int WaterMl);

/// <summary>
/// Calorie and macro maths used by the calculator, the profile page and the daily targets.
/// BMR uses the Mifflin–St Jeor equation; the goal then adjusts calories and protein.
/// </summary>
public static class NutritionCalculator
{
    public static double ActivityFactor(ActivityLevel level) => level switch
    {
        ActivityLevel.Sedentary => 1.2,
        ActivityLevel.Light => 1.375,
        ActivityLevel.Moderate => 1.55,
        ActivityLevel.Active => 1.725,
        _ => 1.9,
    };

    /// <summary>Calorie change relative to maintenance (TDEE).</summary>
    public static double GoalFactor(Goal goal) => goal switch
    {
        Goal.BuildMuscle => 1.10,
        Goal.GetStronger => 1.05,
        Goal.LoseWeight => 0.80,
        Goal.Recomposition => 0.90,
        _ => 1.0,
    };

    /// <summary>Grams of protein per kg of body weight.</summary>
    public static double ProteinPerKg(Goal goal) => goal switch
    {
        Goal.BuildMuscle => 2.0,
        Goal.GetStronger => 1.8,
        Goal.LoseWeight => 2.2,
        Goal.Recomposition => 2.2,
        _ => 1.6,
    };

    public static double Bmr(Sex sex, double weightKg, double heightCm, int age)
        => 10 * weightKg + 6.25 * heightCm - 5 * age + (sex == Sex.Male ? 5 : -161);

    public static DailyTargets Calculate(Sex sex, int age, double heightCm, double weightKg, ActivityLevel activity, Goal goal)
    {
        double bmr = Bmr(sex, weightKg, heightCm, age);
        double tdee = bmr * ActivityFactor(activity);
        double kcal = Math.Max(1200, tdee * GoalFactor(goal));
        double protein = weightKg * ProteinPerKg(goal);
        double fat = Math.Max(kcal * 0.25 / 9, weightKg * 0.6);
        double carbs = Math.Max(0, (kcal - protein * 4 - fat * 9) / 4);
        return new DailyTargets(Math.Round(bmr), Math.Round(tdee), Math.Round(kcal), Math.Round(protein), Math.Round(carbs), Math.Round(fat), WaterGoalMl(weightKg));
    }

    public static DailyTargets For(User u) => Calculate(u.Sex, u.Age, u.HeightCm, u.WeightKg, u.ActivityLevel, u.Goal);

    /// <summary>Water goal: 35 ml per kg of body weight, rounded to 50 ml.</summary>
    public static int WaterGoalMl(double weightKg) => (int)(Math.Round(weightKg * 35 / 50) * 50);

    public static double Bmi(double weightKg, double heightCm)
        => heightCm <= 0 ? 0 : weightKg / Math.Pow(heightCm / 100, 2);

    /// <summary>Returns the localization key of the BMI category.</summary>
    public static string BmiCategoryKey(double bmi) => bmi switch
    {
        <= 0 => "Bmi_Unknown",
        < 18.5 => "Bmi_Under",
        < 25 => "Bmi_Normal",
        < 30 => "Bmi_Over",
        _ => "Bmi_Obese",
    };

    // Daily reference intakes used for the vitamins & minerals bars.
    public static double VitaminATarget(Sex s) => s == Sex.Male ? 900 : 700;     // µg
    public static double VitaminCTarget(Sex s) => s == Sex.Male ? 90 : 75;       // mg
    public static double VitaminDTarget(Sex s) => 15;                            // µg
    public static double CalciumTarget(Sex s) => 1000;                           // mg
    public static double IronTarget(Sex s) => s == Sex.Male ? 8 : 18;            // mg
    public static double PotassiumTarget(Sex s) => s == Sex.Male ? 3400 : 2600;  // mg
    public static double FiberTarget(double kcal) => Math.Round(kcal / 1000 * 14); // g
}
