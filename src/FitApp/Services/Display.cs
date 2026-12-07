using FitApp.Models;

namespace FitApp.Services;

/// <summary>Picks the right language for database content (exercise and food names).</summary>
public static class Display
{
    public static ExerciseText Text(Exercise e)
        => e.Texts.FirstOrDefault(t => t.Lang == Loc.Code) ?? e.Texts.FirstOrDefault(t => t.Lang == "en") ?? e.Texts.FirstOrDefault()
           ?? new ExerciseText { Name = "?" };

    public static string Name(Exercise e) => Text(e).Name;

    public static string Name(Food f) => Loc.Code switch
    {
        "ar" when !string.IsNullOrWhiteSpace(f.NameAr) => f.NameAr,
        "tr" when !string.IsNullOrWhiteSpace(f.NameTr) => f.NameTr,
        "fr" when !string.IsNullOrWhiteSpace(f.NameFr) => f.NameFr,
        _ => f.NameEn,
    };

    /// <summary>Full path of the exercise's looping technique video, or null if there is none.</summary>
    public static string? VideoPath(Exercise e)
    {
        if (!string.IsNullOrWhiteSpace(e.CustomVideoPath) && File.Exists(e.CustomVideoPath)) return e.CustomVideoPath;
        if (e.Key == null) return null;
        string path = Path.Combine(AppContext.BaseDirectory, "Assets", "Videos", e.Key + ".mp4");
        return File.Exists(path) ? path : null;
    }

    public static string Duration(int seconds)
    {
        var t = TimeSpan.FromSeconds(seconds);
        return t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{t.Minutes:00}:{t.Seconds:00}";
    }

    public static string Minutes(int seconds) => Loc.F("Fmt_Minutes", Math.Round(seconds / 60.0));
}
