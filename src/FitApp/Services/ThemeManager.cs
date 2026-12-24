using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FitApp.Models;

namespace FitApp.Services;

/// <summary>Swaps the color dictionary (Dark / Light / Performance / NewYear) at runtime.</summary>
public static class ThemeManager
{
    public static AppTheme Current { get; private set; } = AppTheme.Performance;
    public static event Action? ThemeChanged;

    public static void Apply(AppTheme theme)
    {
        var dicts = Application.Current.Resources.MergedDictionaries;
        var dict = new ResourceDictionary { Source = new Uri($"pack://application:,,,/Themes/{theme}.xaml") };
        // Index 0 is always the color dictionary (see App.xaml).
        dicts[0] = dict;
        Current = theme;
        _icon = LoadIcon(theme);
        foreach (Window w in Application.Current.Windows) StyleWindow(w);
        ThemeChanged?.Invoke();
    }

    private static BitmapFrame? _icon;

    /// <summary>Lime icon for Performance, gold for New Year, blue for Dark and Light.</summary>
    private static BitmapFrame LoadIcon(AppTheme theme)
    {
        string file = theme switch
        {
            AppTheme.Performance => "icon-lime",
            AppTheme.NewYear => "icon-gold",
            _ => "icon-blue",
        };
        return BitmapFrame.Create(new Uri($"pack://application:,,,/Assets/Images/{file}.ico"));
    }

    /// <summary>Gives a window the icon (title bar and taskbar) and the title bar of the current theme.</summary>
    public static void StyleWindow(Window window)
    {
        window.Icon = _icon;
        StyleTitleBar(window);
    }

    /// <summary>Makes the Windows title bar dark or light to match the theme (Windows 10 2004 and newer; ignored elsewhere).</summary>
    private static void StyleTitleBar(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero) return;
        int dark = Current == AppTheme.Light ? 0 : 1;
        _ = DwmSetWindowAttribute(handle, UseImmersiveDarkMode, ref dark, sizeof(int));
    }

    private const int UseImmersiveDarkMode = 20;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    public static Color Color(string key) => Application.Current.Resources[key + "Color"] is Color c ? c : Colors.Gray;

    public static Brush Brush(string key) => Application.Current.Resources[key + "Brush"] as Brush ?? Brushes.Gray;
}
