using System.Globalization;
using FitApp.Models;

namespace FitApp.Services;

/// <summary>Converts between the stored metric values and the units the user picked.</summary>
public static class Units
{
    public const double KgPerLb = 0.45359237;
    public const double CmPerIn = 2.54;

    public static WeightUnit WeightUnit => Session.User?.WeightUnit ?? WeightUnit.Kg;
    public static HeightUnit HeightUnit => Session.User?.HeightUnit ?? HeightUnit.Cm;

    public static double KgToDisplay(double kg) => WeightUnit == WeightUnit.Kg ? kg : kg / KgPerLb;
    public static double DisplayToKg(double value) => WeightUnit == WeightUnit.Kg ? value : value * KgPerLb;
    public static double CmToDisplay(double cm) => HeightUnit == HeightUnit.Cm ? cm : cm / CmPerIn;
    public static double DisplayToCm(double value) => HeightUnit == HeightUnit.Cm ? value : value * CmPerIn;

    public static string WeightLabel => Loc.T(WeightUnit == WeightUnit.Kg ? "Unit_Kg" : "Unit_Lb");
    public static string HeightLabel => Loc.T(HeightUnit == HeightUnit.Cm ? "Unit_Cm" : "Unit_In");

    public static string FormatWeight(double kg) => $"{Num(KgToDisplay(kg), 1)} {WeightLabel}";
    public static string FormatHeight(double cm) => $"{Num(CmToDisplay(cm), 1)} {HeightLabel}";

    public static string Num(double v, int decimals = 0) => Math.Round(v, decimals).ToString("0." + new string('#', Math.Max(decimals, 0)), CultureInfo.InvariantCulture).TrimEnd('.');

    /// <summary>Parses numbers typed with either "." or "," as the decimal separator.</summary>
    public static bool TryParse(string? text, out double value)
    {
        text = (text ?? "").Trim().Replace(',', '.');
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }
}
