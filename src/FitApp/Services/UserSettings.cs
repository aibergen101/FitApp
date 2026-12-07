using FitApp.Data;
using FitApp.Models;

namespace FitApp.Services;

/// <summary>Applies a setting immediately and saves it to the logged-in user's row.</summary>
public static class UserSettings
{
    public static void Save(Action<User> change)
    {
        if (Session.User == null) return;
        change(Session.User);
        using var db = new AppDbContext();
        var u = db.Users.Find(Session.UserId);
        if (u == null) return;
        change(u);
        db.SaveChanges();
    }

    public static void ApplyAll(User u)
    {
        ThemeManager.Apply(u.Theme);
        Loc.Apply(u.Language);
        AppSettings.LastTheme = u.Theme;
        AppSettings.LastLanguage = u.Language;
    }
}
