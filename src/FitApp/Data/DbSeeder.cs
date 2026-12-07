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
        double Fat, double Fiber, double VitaminA, double VitaminC, double VitaminD, double Calcium, double Iron, double Potassium);

    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    /// <summary>Default sets/reps for each built-in exercise (used by the ready-made plans).</summary>
    public static Dictionary<string, (int sets, int reps)> Defaults { get; } = new();

    public static void Initialize()
    {
        using var db = new AppDbContext();
        db.Database.EnsureCreated();

        var exercises = Load<List<SeedExercise>>("exercises.json");
        foreach (var e in exercises) Defaults[e.Key] = (e.Sets, e.Reps);

        if (!db.Exercises.Any(e => !e.IsCustom))
        {
            foreach (var e in exercises)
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
        }

        if (!db.Foods.Any(f => !f.IsCustom))
        {
            foreach (var f in Load<List<SeedFood>>("foods.json"))
            {
                db.Foods.Add(new Food
                {
                    NameEn = f.NameEn, NameAr = f.NameAr, NameTr = f.NameTr, NameFr = f.NameFr,
                    Kcal = f.Kcal, Protein = f.Protein, Carbs = f.Carbs, Fat = f.Fat, Fiber = f.Fiber,
                    VitaminA = f.VitaminA, VitaminC = f.VitaminC, VitaminD = f.VitaminD,
                    Calcium = f.Calcium, Iron = f.Iron, Potassium = f.Potassium,
                });
            }
        }
        db.SaveChanges();
    }

    private static T Load<T>(string file)
    {
        var asm = Assembly.GetExecutingAssembly();
        string name = asm.GetManifestResourceNames().First(n => n.EndsWith("Seed." + file));
        using var stream = asm.GetManifestResourceStream(name)!;
        return JsonSerializer.Deserialize<T>(stream, Json)!;
    }
}
