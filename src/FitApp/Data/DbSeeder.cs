using System.Reflection;
using System.Text.Json;
using FitApp.Models;

namespace FitApp.Data;

/// <summary>Creates the database on first run and fills it with the basic foods and exercises.</summary>
public static class DbSeeder
{
    private record SeedText(string Name, List<string> Steps, List<string> Tips, List<string> Mistakes);
    private record SeedExercise(string Key, string Group, string Equipment, int Sets, int Reps, Dictionary<string, SeedText> Texts);
    private record SeedFood(string NameEn, string NameAr, string NameTr, string NameFr, double Kcal, double Protein, double Carbs,
        double Fat, double Fiber);

    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    /// <summary>Default sets/reps for each built-in exercise (used by the ready-made plans).</summary>
    public static Dictionary<string, (int sets, int reps)> Defaults { get; } = new();

    /// <summary>Exercises of earlier versions without real footage, and what took their place.</summary>
    private static readonly Dictionary<string, string> Replaced = new()
    {
        ["barbell_row"] = "seated_row",
        ["rear_delt_fly"] = "one_arm_row",
        ["lunge"] = "reverse_lunge",
        ["calf_raise"] = "step_up",
        ["front_raise"] = "dumbbell_shoulder_press",
        ["overhead_triceps_extension"] = "parallel_dip",
        ["lying_leg_raise"] = "hanging_leg_raise",
    };

    public static void Initialize()
    {
        EnsureCompatibleDatabase();
        using var db = new AppDbContext();

        var exercises = Load<List<SeedExercise>>("exercises.json");
        foreach (var e in exercises) Defaults[e.Key] = (e.Sets, e.Reps);

        var known = db.Exercises.Where(e => !e.IsCustom).Select(e => e.Key).ToHashSet();
        foreach (var e in exercises.Where(e => !known.Contains(e.Key)))
        {
            var ex = new Exercise
            {
                Key = e.Key,
                MuscleGroup = Enum.Parse<MuscleGroup>(e.Group),
                Equipment = e.Equipment,
            };
            foreach (var (lang, t) in e.Texts)
            {
                ex.Texts.Add(new ExerciseText
                {
                    Lang = lang,
                    Name = t.Name,
                    Steps = string.Join("\n", t.Steps),
                    Tips = string.Join("\n", t.Tips),
                    Mistakes = string.Join("\n", t.Mistakes),
                });
            }
            db.Exercises.Add(ex);
        }

        if (!db.Foods.Any(f => !f.IsCustom))
        {
            foreach (var f in Load<List<SeedFood>>("foods.json"))
            {
                db.Foods.Add(new Food
                {
                    NameEn = f.NameEn, NameAr = f.NameAr, NameTr = f.NameTr, NameFr = f.NameFr,
                    Kcal = f.Kcal, Protein = f.Protein, Carbs = f.Carbs, Fat = f.Fat, Fiber = f.Fiber,
                });
            }
        }
        db.SaveChanges();
        ReplaceOldExercises(db);
    }

    /// <summary>
    /// Databases from earlier versions still have the exercises in <see cref="Replaced"/>. Saved workouts get the new exercise.
    /// An old one that was already trained stays in the database, so the history keeps its name (Repo.Exercises hides it).
    /// </summary>
    private static void ReplaceOldExercises(AppDbContext db)
    {
        var byKey = db.Exercises.Where(e => !e.IsCustom).ToDictionary(e => e.Key!);
        foreach (var (oldKey, newKey) in Replaced)
        {
            if (!byKey.TryGetValue(oldKey, out var old)) continue;
            int newId = byKey[newKey].Id;
            foreach (var item in db.TemplateExercises.Where(t => t.ExerciseId == old.Id).ToList())
            {
                if (db.TemplateExercises.Any(t => t.WorkoutTemplateId == item.WorkoutTemplateId && t.ExerciseId == newId)) db.TemplateExercises.Remove(item);
                else item.ExerciseId = newId;
            }
            db.SaveChanges();
            if (!db.SessionExercises.Any(s => s.ExerciseId == old.Id)) db.Exercises.Remove(old);
        }
        db.SaveChanges();
    }

    /// <summary>
    /// Creates the database, or replaces one whose tables don't match this version of the app
    /// (for example a fitapp.db left by an older build). The old file is kept as a renamed backup.
    /// </summary>
    private static void EnsureCompatibleDatabase()
    {
        using (var db = new AppDbContext())
        {
            db.Database.EnsureCreated();
            if (SchemaMatches(db)) return;
        }

        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        string backup = $"{AppDbContext.DatabasePath}.old-{DateTime.Now:yyyyMMdd-HHmmss}";
        File.Move(AppDbContext.DatabasePath, backup);
        foreach (var suffix in new[] { "-wal", "-shm" })
            if (File.Exists(AppDbContext.DatabasePath + suffix)) File.Delete(AppDbContext.DatabasePath + suffix);

        using var fresh = new AppDbContext();
        fresh.Database.EnsureCreated();
    }

    /// <summary>Runs a tiny query against every table; an old or foreign schema throws "no such table/column".</summary>
    private static bool SchemaMatches(AppDbContext db)
    {
        try
        {
            _ = db.Users.Select(x => new { x.Id, x.Username, x.PasswordHash, x.PasswordSalt, x.Theme, x.Language, x.WeightUnit, x.HeightUnit, x.TargetWeightKg, x.WantsReadyMealPlan }).FirstOrDefault();
            _ = db.AppSettings.FirstOrDefault();
            _ = db.Exercises.FirstOrDefault();
            _ = db.ExerciseTexts.FirstOrDefault();
            _ = db.Foods.FirstOrDefault();
            _ = db.MealEntries.FirstOrDefault();
            _ = db.WeightEntries.FirstOrDefault();
            _ = db.WorkoutTemplates.FirstOrDefault();
            _ = db.TemplateExercises.FirstOrDefault();
            _ = db.PlannedWorkouts.FirstOrDefault();
            _ = db.WorkoutSessions.FirstOrDefault();
            _ = db.SessionExercises.FirstOrDefault();
            _ = db.SetEntries.FirstOrDefault();
            return true;
        }
        catch (Microsoft.Data.Sqlite.SqliteException)
        {
            return false;
        }
    }

    private static T Load<T>(string file)
    {
        var asm = Assembly.GetExecutingAssembly();
        string name = asm.GetManifestResourceNames().First(n => n.EndsWith("Seed." + file));
        using var stream = asm.GetManifestResourceStream(name)!;
        return JsonSerializer.Deserialize<T>(stream, Json)!;
    }
}
