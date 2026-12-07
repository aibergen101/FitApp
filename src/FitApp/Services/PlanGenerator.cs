using FitApp.Data;
using FitApp.Models;
using Microsoft.EntityFrameworkCore;

namespace FitApp.Services;

/// <summary>Builds the ready-made training plan from the onboarding answers.</summary>
public static class PlanGenerator
{
    private static readonly Dictionary<string, string[]> Workouts = new()
    {
        ["Plan_FullBodyA"] = ["squat", "bench_press", "barbell_row", "overhead_press", "plank"],
        ["Plan_FullBodyB"] = ["deadlift", "incline_dumbbell_press", "lat_pulldown", "lunge", "biceps_curl", "crunch"],
        ["Plan_UpperA"] = ["bench_press", "barbell_row", "overhead_press", "lat_pulldown", "biceps_curl", "overhead_triceps_extension"],
        ["Plan_LowerA"] = ["squat", "romanian_deadlift", "calf_raise", "plank", "lying_leg_raise"],
        ["Plan_UpperB"] = ["incline_dumbbell_press", "pull_up", "lateral_raise", "dumbbell_fly", "hammer_curl", "bench_dip"],
        ["Plan_LowerB"] = ["deadlift", "lunge", "calf_raise", "crunch", "mountain_climber"],
        ["Plan_Push"] = ["bench_press", "overhead_press", "incline_dumbbell_press", "lateral_raise", "overhead_triceps_extension", "bench_dip"],
        ["Plan_Pull"] = ["deadlift", "pull_up", "barbell_row", "rear_delt_fly", "biceps_curl", "hammer_curl"],
        ["Plan_Legs"] = ["squat", "romanian_deadlift", "lunge", "calf_raise", "plank", "lying_leg_raise"],
    };

    /// <summary>Which workouts rotate, depending on training days per week.</summary>
    private static string[] Split(int days) => days switch
    {
        <= 3 => ["Plan_FullBodyA", "Plan_FullBodyB"],
        4 => ["Plan_UpperA", "Plan_LowerA", "Plan_UpperB", "Plan_LowerB"],
        _ => ["Plan_Push", "Plan_Pull", "Plan_Legs"],
    };

    /// <summary>Training weekdays (Monday = 0).</summary>
    private static int[] Weekdays(int days) => days switch
    {
        <= 2 => [0, 3],
        3 => [0, 2, 4],
        4 => [0, 1, 3, 4],
        5 => [0, 1, 2, 4, 5],
        _ => [0, 1, 2, 3, 4, 5],
    };

    /// <summary>Creates the plan's workouts and plans them on the calendar for the next 4 weeks.</summary>
    public static void CreateReadyPlan(int userId, Goal goal, Experience experience, int daysPerWeek, int weeks = 4)
    {
        using var db = new AppDbContext();
        var exercises = db.Exercises.Where(e => e.Key != null).ToDictionary(e => e.Key!, e => e.Id);

        // Remove an old ready plan (future plans only) before creating a new one.
        var oldTemplates = db.WorkoutTemplates.Where(t => t.UserId == userId && t.IsFromReadyPlan).ToList();
        if (oldTemplates.Count > 0)
        {
            var ids = oldTemplates.Select(t => t.Id).ToList();
            db.PlannedWorkouts.RemoveRange(db.PlannedWorkouts.Where(p => ids.Contains(p.WorkoutTemplateId) && p.Date >= DateTime.Today));
            foreach (var t in oldTemplates) t.IsFromReadyPlan = false;
            db.SaveChanges();
        }

        var templates = new List<WorkoutTemplate>();
        foreach (var key in Split(daysPerWeek))
        {
            var t = new WorkoutTemplate { UserId = userId, Name = Loc.T(key), IsFromReadyPlan = true };
            int order = 0;
            foreach (var exKey in Workouts[key])
            {
                if (!exercises.TryGetValue(exKey, out int exId)) continue;
                var (sets, reps) = DbSeeder.Defaults.TryGetValue(exKey, out var d) ? d : (3, 10);
                (sets, reps) = Adjust(sets, reps, goal, experience, exKey);
                t.Exercises.Add(new TemplateExercise { ExerciseId = exId, Order = order++, Sets = sets, Reps = reps });
            }
            templates.Add(t);
        }
        db.WorkoutTemplates.AddRange(templates);
        db.SaveChanges();

        var weekdays = Weekdays(daysPerWeek);
        var monday = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
        int next = 0;
        for (int w = 0; w < weeks; w++)
        {
            foreach (int wd in weekdays)
            {
                var date = monday.AddDays(w * 7 + wd);
                if (date < DateTime.Today) continue;
                db.PlannedWorkouts.Add(new PlannedWorkout { UserId = userId, Date = date, WorkoutTemplateId = templates[next % templates.Count].Id });
                next++;
            }
        }
        db.SaveChanges();
    }

    private static (int sets, int reps) Adjust(int sets, int reps, Goal goal, Experience exp, string key)
    {
        bool timed = key == "plank";
        if (!timed)
        {
            switch (goal)
            {
                case Goal.GetStronger: sets += 1; reps = Math.Max(4, reps - 3); break;
                case Goal.LoseWeight: reps += 3; break;
                case Goal.BuildMuscle: reps = Math.Max(reps, 8); break;
            }
        }
        if (exp == Experience.Beginner) sets = Math.Min(sets, 3);
        if (exp == Experience.Advanced) sets += 1;
        return (sets, reps);
    }
}
