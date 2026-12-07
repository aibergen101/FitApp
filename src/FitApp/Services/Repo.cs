using FitApp.Data;
using FitApp.Models;
using Microsoft.EntityFrameworkCore;

namespace FitApp.Services;

public record NutritionTotals(double Kcal, double Protein, double Carbs, double Fat, double Fiber,
    double VitaminA, double VitaminC, double VitaminD, double Calcium, double Iron, double Potassium);

/// <summary>Common database queries used by several pages.</summary>
public static class Repo
{
    public static NutritionTotals Totals(IEnumerable<MealEntry> entries)
    {
        double k = 0, p = 0, c = 0, f = 0, fi = 0, va = 0, vc = 0, vd = 0, ca = 0, fe = 0, po = 0;
        foreach (var e in entries)
        {
            if (e.Food == null) continue;
            double m = e.Grams / 100;
            k += e.Food.Kcal * m; p += e.Food.Protein * m; c += e.Food.Carbs * m; f += e.Food.Fat * m; fi += e.Food.Fiber * m;
            va += e.Food.VitaminA * m; vc += e.Food.VitaminC * m; vd += e.Food.VitaminD * m;
            ca += e.Food.Calcium * m; fe += e.Food.Iron * m; po += e.Food.Potassium * m;
        }
        return new NutritionTotals(k, p, c, f, fi, va, vc, vd, ca, fe, po);
    }

    public static List<MealEntry> Meals(AppDbContext db, DateTime date)
        => db.MealEntries.Include(m => m.Food).Where(m => m.UserId == Session.UserId && m.Date == date.Date).ToList();

    public static double CaloriesOn(DateTime date)
    {
        using var db = new AppDbContext();
        return Totals(Meals(db, date)).Kcal;
    }

    public static int WaterOn(DateTime date)
    {
        using var db = new AppDbContext();
        return db.WaterEntries.Where(w => w.UserId == Session.UserId && w.Date == date.Date).Sum(w => (int?)w.Ml) ?? 0;
    }

    public static void AddWater(int ml)
    {
        using var db = new AppDbContext();
        db.WaterEntries.Add(new WaterEntry { UserId = Session.UserId, Date = DateTime.Today, Ml = ml });
        db.SaveChanges();
    }

    /// <summary>Logs today's weigh-in (replacing an earlier one from today) and updates the profile weight.</summary>
    public static void LogWeight(double kg)
    {
        using var db = new AppDbContext();
        var today = db.WeightEntries.FirstOrDefault(w => w.UserId == Session.UserId && w.Date == DateTime.Today);
        if (today == null) db.WeightEntries.Add(new WeightEntry { UserId = Session.UserId, Date = DateTime.Today, WeightKg = kg });
        else today.WeightKg = kg;
        var user = db.Users.Find(Session.UserId)!;
        user.WeightKg = kg;
        db.SaveChanges();
        Session.User!.WeightKg = kg;
    }

    public static List<WorkoutTemplate> Templates(AppDbContext db)
        => db.WorkoutTemplates.Include(t => t.Exercises).ThenInclude(e => e.Exercise).ThenInclude(e => e!.Texts)
            .Where(t => t.UserId == Session.UserId).OrderBy(t => t.Name).ToList();

    public static List<Exercise> Exercises(AppDbContext db)
        => db.Exercises.Include(e => e.Texts).Where(e => !e.IsCustom || e.UserId == Session.UserId).ToList();

    public static List<WorkoutSession> Sessions(AppDbContext db, DateTime from, DateTime to)
        => db.WorkoutSessions.Include(s => s.Exercises).ThenInclude(e => e.Sets)
            .Include(s => s.Exercises).ThenInclude(e => e.Exercise).ThenInclude(e => e!.Texts)
            .Where(s => s.UserId == Session.UserId && s.StartedAt >= from && s.StartedAt < to)
            .OrderByDescending(s => s.StartedAt).ToList();

    public static double Volume(WorkoutSession s) => s.Exercises.Sum(e => e.Sets.Sum(x => x.Reps * x.WeightKg));
    public static int SetCount(WorkoutSession s) => s.Exercises.Sum(e => e.Sets.Count);
}
