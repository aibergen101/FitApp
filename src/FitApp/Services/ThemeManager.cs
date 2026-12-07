using System.Windows;
using System.Windows.Media;
using FitApp.Models;

namespace FitApp.Services;

/// <summary>Swaps the color dictionary (Dark / Light / Performance) at runtime.</summary>
public static class ThemeManager
{
    public static AppTheme Current { get; private set; } = AppTheme.Dark;
    public static event Action? ThemeChanged;

    public static void Apply(AppTheme theme)
    {
        var dicts = Application.Current.Resources.MergedDictionaries;
        var dict = new ResourceDictionary { Source = new Uri($"pack://application:,,,/Themes/{theme}.xaml") };
        // Index 0 is always the color dictionary (see App.xaml).
        dicts[0] = dict;
        Current = theme;
        ThemeChanged?.Invoke();
    }

    public static Color Color(string key) => Application.Current.Resources[key + "Color"] is Color c ? c : Colors.Gray;

    public static Brush Brush(string key) => Application.Current.Resources[key + "Brush"] as Brush ?? Brushes.Gray;
}
