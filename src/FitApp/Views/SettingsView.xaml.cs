using System.Windows;
using System.Windows.Controls;
using FitApp.Data;
using FitApp.Models;
using FitApp.Services;

namespace FitApp.Views;

/// <summary>Theme, units and language. Every change applies and saves instantly.</summary>
public partial class SettingsView : UserControl
{
    private static readonly Dictionary<AppLanguage, string> LanguageNames = new()
    {
        [AppLanguage.English] = "English",
        [AppLanguage.Arabic] = "العربية",
        [AppLanguage.Turkish] = "Türkçe",
        [AppLanguage.French] = "Français",
    };

    public SettingsView()
    {
        InitializeComponent();
        var u = Session.User!;

        Ui.FillChips(ThemePanel, "theme", u.Theme, t =>
        {
            UserSettings.Save(x => x.Theme = t);
            AppSettings.LastTheme = t;
            Dispatcher.BeginInvoke(() => ThemeManager.Apply(t)); // the page is rebuilt after the theme changes
        });
        Ui.FillChips(WeightUnitPanel, "wu", u.WeightUnit, w => UserSettings.Save(x => x.WeightUnit = w));
        Ui.FillChips(HeightUnitPanel, "hu", u.HeightUnit, h => UserSettings.Save(x => x.HeightUnit = h));

        foreach (var lang in Enum.GetValues<AppLanguage>())
        {
            var rb = new RadioButton { Style = (Style)FindResource("Chip"), GroupName = "lang", Content = LanguageNames[lang], IsChecked = lang == u.Language };
            rb.Checked += (_, _) =>
            {
                UserSettings.Save(x => x.Language = lang);
                AppSettings.LastLanguage = lang;
                Dispatcher.BeginInvoke(() => Loc.Apply(lang));
            };
            LanguagePanel.Children.Add(rb);
        }

        AboutText.Text = Loc.F("Settings_AboutText", AppDbContext.DatabasePath);
    }
}
