using FitApp.Models;
using Microsoft.EntityFrameworkCore;

namespace FitApp.Data;

public class AppDbContext : DbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Exercise> Exercises => Set<Exercise>();
    public DbSet<ExerciseText> ExerciseTexts => Set<ExerciseText>();
    public DbSet<Food> Foods => Set<Food>();
    public DbSet<MealEntry> MealEntries => Set<MealEntry>();
    public DbSet<WaterEntry> WaterEntries => Set<WaterEntry>();
    public DbSet<WeightEntry> WeightEntries => Set<WeightEntry>();
    public DbSet<WorkoutTemplate> WorkoutTemplates => Set<WorkoutTemplate>();
    public DbSet<TemplateExercise> TemplateExercises => Set<TemplateExercise>();
    public DbSet<PlannedWorkout> PlannedWorkouts => Set<PlannedWorkout>();
    public DbSet<WorkoutSession> WorkoutSessions => Set<WorkoutSession>();
    public DbSet<SessionExercise> SessionExercises => Set<SessionExercise>();
    public DbSet<SetEntry> SetEntries => Set<SetEntry>();
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();

    /// <summary>The database lives in %LocalAppData%\FitApp\fitapp.db, so it works fully offline.</summary>
    public static string DataFolder
    {
        get
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FitApp");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    public static string DatabasePath => Path.Combine(DataFolder, "fitapp.db");

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseSqlite($"Data Source={DatabasePath}");

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(u => u.Username).IsUnique();
        b.Entity<AppSetting>().HasKey(s => s.Key);
        b.Entity<ExerciseText>().HasIndex(t => new { t.ExerciseId, t.Lang }).IsUnique();
        b.Entity<MealEntry>().HasIndex(m => new { m.UserId, m.Date });
        b.Entity<WaterEntry>().HasIndex(w => new { w.UserId, w.Date });
        b.Entity<WeightEntry>().HasIndex(w => new { w.UserId, w.Date });
        b.Entity<PlannedWorkout>().HasIndex(p => new { p.UserId, p.Date });
        b.Entity<WorkoutSession>().HasIndex(s => new { s.UserId, s.StartedAt });

        b.Entity<TemplateExercise>().HasOne(t => t.Exercise).WithMany().OnDelete(DeleteBehavior.Cascade);
        b.Entity<SessionExercise>().HasOne(t => t.Exercise).WithMany().OnDelete(DeleteBehavior.Cascade);
        b.Entity<PlannedWorkout>().HasOne(p => p.WorkoutTemplate).WithMany().OnDelete(DeleteBehavior.Cascade);
    }
}
