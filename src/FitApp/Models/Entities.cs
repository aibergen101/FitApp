namespace FitApp.Models;

// All body measurements are stored in metric (kg, cm). Units are converted only for display,
// so switching kg/lb or cm/in never changes what is saved and never causes rounding drift.

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string PasswordSalt { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? PhotoPath { get; set; }
    public Sex Sex { get; set; }
    public DateTime BirthDate { get; set; } = new(2000, 1, 1);
    public double HeightCm { get; set; }
    public double WeightKg { get; set; }
    public double TargetWeightKg { get; set; }
    public Goal Goal { get; set; }
    public Experience Experience { get; set; }
    public ActivityLevel ActivityLevel { get; set; }
    public int TrainingDaysPerWeek { get; set; } = 3;
    public bool WantsReadyWorkoutPlan { get; set; } = true;
    public bool WantsReadyMealPlan { get; set; } = true;

    // Settings (applied and saved instantly from the Settings page)
    public AppTheme Theme { get; set; } = AppTheme.Dark;
    public AppLanguage Language { get; set; } = AppLanguage.English;
    public WeightUnit WeightUnit { get; set; } = WeightUnit.Kg;
    public HeightUnit HeightUnit { get; set; } = HeightUnit.Cm;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public int Age
    {
        get
        {
            var today = DateTime.Today;
            int age = today.Year - BirthDate.Year;
            if (BirthDate.Date > today.AddYears(-age)) age--;
            return Math.Max(age, 0);
        }
    }
}

public class Exercise
{
    public int Id { get; set; }
    /// <summary>Stable key for built-in exercises (also the video file name). Null for custom ones.</summary>
    public string? Key { get; set; }
    public MuscleGroup MuscleGroup { get; set; }
    public string Equipment { get; set; } = "";
    public bool IsCustom { get; set; }
    /// <summary>Owner of a custom exercise. Built-in exercises have no owner.</summary>
    public int? UserId { get; set; }
    /// <summary>Optional path of a video file for a custom exercise.</summary>
    public string? CustomVideoPath { get; set; }
    public List<ExerciseText> Texts { get; set; } = new();
}

/// <summary>Name and technique of an exercise in one language ("en", "ar", "tr", "fr").</summary>
public class ExerciseText
{
    public int Id { get; set; }
    public int ExerciseId { get; set; }
    public Exercise? Exercise { get; set; }
    public string Lang { get; set; } = "en";
    public string Name { get; set; } = "";
    /// <summary>One step per line.</summary>
    public string Steps { get; set; } = "";
    public string Tips { get; set; } = "";
    public string Mistakes { get; set; } = "";
}

public class Food
{
    public int Id { get; set; }
    public string NameEn { get; set; } = "";
    public string NameAr { get; set; } = "";
    public string NameTr { get; set; } = "";
    public string NameFr { get; set; } = "";
    public bool IsCustom { get; set; }
    public int? UserId { get; set; }

    // Nutrition per 100 g
    public double Kcal { get; set; }
    public double Protein { get; set; }
    public double Carbs { get; set; }
    public double Fat { get; set; }
    public double Fiber { get; set; }
    public double VitaminA { get; set; }   // µg
    public double VitaminC { get; set; }   // mg
    public double VitaminD { get; set; }   // µg
    public double Calcium { get; set; }    // mg
    public double Iron { get; set; }       // mg
    public double Potassium { get; set; }  // mg
}

public class MealEntry
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public DateTime Date { get; set; }
    public MealType Meal { get; set; }
    public int FoodId { get; set; }
    public Food? Food { get; set; }
    public double Grams { get; set; }
}

public class WaterEntry
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public DateTime Date { get; set; }
    public int Ml { get; set; }
}

public class WeightEntry
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public DateTime Date { get; set; }
    public double WeightKg { get; set; }
}

/// <summary>A reusable workout ("Save as a workout").</summary>
public class WorkoutTemplate
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Name { get; set; } = "";
    public bool IsFromReadyPlan { get; set; }
    public List<TemplateExercise> Exercises { get; set; } = new();
}

public class TemplateExercise
{
    public int Id { get; set; }
    public int WorkoutTemplateId { get; set; }
    public int ExerciseId { get; set; }
    public Exercise? Exercise { get; set; }
    public int Order { get; set; }
    public int Sets { get; set; } = 3;
    public int Reps { get; set; } = 10;
}

/// <summary>A workout planned on a calendar day.</summary>
public class PlannedWorkout
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public DateTime Date { get; set; }
    public int WorkoutTemplateId { get; set; }
    public WorkoutTemplate? WorkoutTemplate { get; set; }
}

/// <summary>A finished workout.</summary>
public class WorkoutSession
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Name { get; set; } = "";
    public DateTime StartedAt { get; set; }
    public int DurationSeconds { get; set; }
    public string Notes { get; set; } = "";
    public int? PlannedWorkoutId { get; set; }
    public List<SessionExercise> Exercises { get; set; } = new();
}

public class SessionExercise
{
    public int Id { get; set; }
    public int WorkoutSessionId { get; set; }
    public int ExerciseId { get; set; }
    public Exercise? Exercise { get; set; }
    public int Order { get; set; }
    public List<SetEntry> Sets { get; set; } = new();
}

public class SetEntry
{
    public int Id { get; set; }
    public int SessionExerciseId { get; set; }
    public int SetNumber { get; set; }
    public int Reps { get; set; }
    public double WeightKg { get; set; }
}

/// <summary>Small key/value store for app-wide settings used before anyone logs in.</summary>
public class AppSetting
{
    public string Key { get; set; } = "";
    public string Value { get; set; } = "";
}
