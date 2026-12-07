using System.Globalization;
using System.Windows;
using FitApp.Models;

namespace FitApp.Services;

/// <summary>
/// Interface translations. XAML uses {DynamicResource L_Key} so text changes instantly;
/// code uses Loc.T("Key"). All texts live in Localization/Strings.cs.
/// </summary>
public static class Loc
{
    public static AppLanguage Language { get; private set; } = AppLanguage.English;
    public static event Action? LanguageChanged;

    public static string Code => Language switch
    {
        AppLanguage.Arabic => "ar",
        AppLanguage.Turkish => "tr",
        AppLanguage.French => "fr",
        _ => "en",
    };

    public static bool IsRtl => Language == AppLanguage.Arabic;
    public static FlowDirection Flow => IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    private static ResourceDictionary? _current;

    public static void Apply(AppLanguage language)
    {
        Language = language;
        int i = (int)language;
        var dict = new ResourceDictionary();
        foreach (var (key, values) in Strings.All)
            dict["L_" + key] = values.Length > i && !string.IsNullOrEmpty(values[i]) ? values[i] : values[0];

        var merged = Application.Current.Resources.MergedDictionaries;
        if (_current != null) merged.Remove(_current);
        merged.Add(dict);
        _current = dict;

        // Gregorian-calendar culture for dates; numbers stay with "." internally.
        var culture = new CultureInfo(Code switch { "ar" => "ar-AE", "tr" => "tr-TR", "fr" => "fr-FR", _ => "en-GB" });
        CultureInfo.CurrentUICulture = culture;

        foreach (Window w in Application.Current.Windows) w.FlowDirection = Flow;
        LanguageChanged?.Invoke();
    }

    public static string T(string key)
    {
        if (Strings.All.TryGetValue(key, out var values))
        {
            int i = (int)Language;
            return values.Length > i && !string.IsNullOrEmpty(values[i]) ? values[i] : values[0];
        }
        return key;
    }

    public static string F(string key, params object[] args) => string.Format(T(key), args);

    public static string Enum<TEnum>(TEnum value) where TEnum : struct, System.Enum => T($"{typeof(TEnum).Name}_{value}");

    public static string MonthName(int month) => T("Month_" + month);

    /// <summary>Short day names, Monday first.</summary>
    public static string DayShort(DayOfWeek d) => T("Day_" + d);

    public static string Date(DateTime d) => $"{d.Day} {MonthName(d.Month)} {d.Year}";
    public static string DateShort(DateTime d) => $"{d.Day} {MonthName(d.Month)}";
}
