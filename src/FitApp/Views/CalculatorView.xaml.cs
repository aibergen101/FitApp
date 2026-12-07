using System.Windows;
using System.Windows.Controls;
using FitApp.Models;
using FitApp.Services;

namespace FitApp.Views;

/// <summary>Calories, protein, carbs and fats calculator (Mifflin–St Jeor + goal adjustment).</summary>
public partial class CalculatorView : UserControl
{
    private bool _ready;

    public CalculatorView()
    {
        InitializeComponent();
        HeightLabel.Text = $"{Loc.T("Field_Height")} ({Units.HeightLabel})";
        WeightLabel.Text = $"{Loc.T("Field_Weight")} ({Units.WeightLabel})";
        UseProfile();
    }

    private void UseProfile()
    {
        _ready = false;
        var u = Session.User!;
        Ui.FillChips(SexPanel, "csex", u.Sex, _ => Calculate());
        Ui.FillChips(ActivityPanel, "cact", u.ActivityLevel, _ => Calculate());
        Ui.FillChips(GoalPanel, "cgoal", u.Goal, _ => Calculate());
        AgeBox.Text = u.Age.ToString();
        HeightBox.Text = Units.Num(Units.CmToDisplay(u.HeightCm), 1);
        WeightBox.Text = Units.Num(Units.KgToDisplay(u.WeightKg), 1);
        _ready = true;
        Calculate();
    }

    private void Calculate()
    {
        if (!_ready) return;
        if (!int.TryParse(AgeBox.Text, out int age) || !Units.TryParse(HeightBox.Text, out double h) || !Units.TryParse(WeightBox.Text, out double w)
            || age <= 0 || h <= 0 || w <= 0)
        {
            KcalText.Text = "—";
            return;
        }
        double cm = Units.DisplayToCm(h), kg = Units.DisplayToKg(w);
        var t = NutritionCalculator.Calculate(Ui.Checked<Sex>(SexPanel) ?? Sex.Male, age, cm, kg,
            Ui.Checked<ActivityLevel>(ActivityPanel) ?? ActivityLevel.Moderate, Ui.Checked<Goal>(GoalPanel) ?? Goal.Maintain);

        KcalText.Text = $"{t.Kcal} {Loc.T("Unit_Kcal")}";
        BmrText.Text = Loc.F("Calc_BmrLine", t.Bmr, t.Tdee);
        ProteinText.Text = $"{t.Protein} g";
        CarbsText.Text = $"{t.Carbs} g";
        FatText.Text = $"{t.Fat} g";
        ProteinPct.Text = $"{Math.Round(t.Protein * 4 / t.Kcal * 100)}%";
        CarbsPct.Text = $"{Math.Round(t.Carbs * 4 / t.Kcal * 100)}%";
        FatPct.Text = $"{Math.Round(t.Fat * 9 / t.Kcal * 100)}%";
        WaterText.Text = Loc.F("Calc_WaterLine", t.WaterMl);
        double bmi = NutritionCalculator.Bmi(kg, cm);
        BmiText.Text = $"{Loc.T("Profile_Bmi")}: {Units.Num(bmi, 1)} — {Loc.T(NutritionCalculator.BmiCategoryKey(bmi))}";
    }

    private void Input_Changed(object sender, TextChangedEventArgs e) => Calculate();
    private void UseProfile_Click(object sender, RoutedEventArgs e) => UseProfile();
}
