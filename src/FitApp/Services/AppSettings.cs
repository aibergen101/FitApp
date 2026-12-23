using FitApp.Data;
using FitApp.Models;

namespace FitApp.Services;

/// <summary>App-wide settings stored in the database (used on the welcome screen before login).</summary>
public static class AppSettings
{
    public static string? Get(string key)
    {
        using var db = new AppDbContext();
        return db.AppSettings.Find(key)?.Value;
    }

    public static void Set(string key, string value)
    {
        using var db = new AppDbContext();
        var s = db.AppSettings.Find(key);
        if (s == null) db.AppSettings.Add(new AppSetting { Key = key, Value = value });
        else s.Value = value;
        db.SaveChanges();
    }

    public static AppLanguage LastLanguage
    {
        get => Enum.TryParse<AppLanguage>(Get("Language"), out var l) ? l : AppLanguage.English;
        set => Set("Language", value.ToString());
    }

    public static AppTheme LastTheme
    {
        get => Enum.TryParse<AppTheme>(Get("Theme"), out var t) ? t : AppTheme.Performance;
        set => Set("Theme", value.ToString());
    }
}
