using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FitApp.Data;
using FitApp.Models;
using FitApp.Services;
using Microsoft.Win32;

namespace FitApp.Views;

/// <summary>Edit photo, name, body numbers and goal; the other onboarding answers open in <see cref="ProfileDetailsWindow"/>. BMI and targets update live; password change checks the old one.</summary>
public partial class ProfileView : UserControl
{
    private bool _ready;
    private string? _photoPath;

    public ProfileView()
    {
        InitializeComponent();
        var u = Session.User!;
        HeightLabel.Text = $"{Loc.T("Field_Height")} ({Units.HeightLabel})";
        WeightLabel.Text = $"{Loc.T("Field_Weight")} ({Units.WeightLabel})";
        TargetLabel.Text = $"{Loc.T("Field_TargetWeight")} ({Units.WeightLabel})";

        NameBox.Text = u.FullName;
        HeightBox.Text = Units.Num(Units.CmToDisplay(u.HeightCm), 1);
        WeightBox.Text = Units.Num(Units.KgToDisplay(u.WeightKg), 1);
        TargetBox.Text = Units.Num(Units.KgToDisplay(u.TargetWeightKg), 1);
        Ui.FillChips(GoalPanel, "pgoal", u.Goal, _ => Recalculate());
        TogglePassword(false);

        _photoPath = u.PhotoPath;
        ShowPhoto();
        _ready = true;
        Recalculate();
    }

    private void More_Click(object sender, RoutedEventArgs e)
    {
        if (new ProfileDetailsWindow { Owner = Window.GetWindow(this) }.ShowDialog() == true) Recalculate();
    }

    private void PasswordToggle_Click(object sender, RoutedEventArgs e) => TogglePassword(!PasswordPanel.IsVisible);

    /// <summary>Shows or hides the password form and turns the arrow on its button.</summary>
    private void TogglePassword(bool open)
    {
        PasswordPanel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        PasswordToggle.Content = $"{Loc.T("Profile_ChangePassword")}  {(open ? "▴" : "▾")}";
    }

    private void ShowPhoto()
    {
        PhotoEllipse.Fill = !string.IsNullOrEmpty(_photoPath) && File.Exists(_photoPath)
            ? new ImageBrush(ShellView.LoadImage(_photoPath)) { Stretch = Stretch.UniformToFill }
            : null;
    }

    private bool TryRead(out double heightCm, out double weightKg)
    {
        heightCm = weightKg = 0;
        if (!Units.TryParse(HeightBox.Text, out var h) || !Units.TryParse(WeightBox.Text, out var w)) return false;
        heightCm = Units.DisplayToCm(h);
        weightKg = Units.DisplayToKg(w);
        return heightCm > 0 && weightKg > 0;
    }

    /// <summary>Live BMI and daily targets while the user types.</summary>
    private void Recalculate()
    {
        if (!_ready) return;
        if (!TryRead(out var cm, out var kg))
        {
            BmiText.Text = "—";
            BmiCategory.Text = "";
            TargetsText.Text = "";
            return;
        }
        double bmi = NutritionCalculator.Bmi(kg, cm);
        BmiText.Text = Units.Num(bmi, 1);
        string cat = NutritionCalculator.BmiCategoryKey(bmi);
        BmiCategory.Text = Loc.T(cat);
        BmiCategory.Foreground = ThemeManager.Brush(cat == "Bmi_Normal" ? "Success" : cat == "Bmi_Obese" ? "Danger" : "Warning");
        var u = Session.User!;
        var t = NutritionCalculator.Calculate(u.Sex, u.Age, cm, kg, u.ActivityLevel, Ui.Checked<Goal>(GoalPanel) ?? Goal.Maintain);
        TargetsText.Text = $"{Loc.T("Macro_Calories")}: {t.Kcal} {Loc.T("Unit_Kcal")}\n" +
                           $"{Loc.T("Macro_Protein")}: {t.Protein} g\n" +
                           $"{Loc.T("Macro_Carbs")}: {t.Carbs} g\n" +
                           $"{Loc.T("Macro_Fat")}: {t.Fat} g\n" +
                           $"{Loc.T("Nutrition_Water")}: {t.WaterMl} {Loc.T("Unit_Ml")}";
    }

    private void Input_Changed(object sender, TextChangedEventArgs e) => Recalculate();

    private void Photo_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "Images (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp" };
        if (dlg.ShowDialog() != true) return;
        var dir = Path.Combine(AppDbContext.DataFolder, "photos");
        Directory.CreateDirectory(dir);
        var dest = Path.Combine(dir, $"user{Session.UserId}_{DateTime.Now:yyyyMMddHHmmss}{Path.GetExtension(dlg.FileName)}");
        File.Copy(dlg.FileName, dest, true);
        _photoPath = dest;
        ShowPhoto();
    }

    private void RemovePhoto_Click(object sender, RoutedEventArgs e)
    {
        _photoPath = null;
        ShowPhoto();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Visibility = Visibility.Collapsed;
        if (string.IsNullOrWhiteSpace(NameBox.Text)) { ShowError(Loc.T("Err_NameRequired")); return; }
        if (!TryRead(out var cm, out var kg) || cm < 100 || cm > 250) { ShowError(Loc.T("Err_Height")); return; }
        if (kg < 30 || kg > 300) { ShowError(Loc.T("Err_Weight")); return; }
        if (!Units.TryParse(TargetBox.Text, out var target) || Units.DisplayToKg(target) < 30 || Units.DisplayToKg(target) > 300) { ShowError(Loc.T("Err_Weight")); return; }

        var old = Session.User!;
        // Keep the stored metric value when the displayed number was not changed, so no rounding drift.
        double heightCm = Units.Num(Units.CmToDisplay(old.HeightCm), 1) == HeightBox.Text.Trim() ? old.HeightCm : cm;
        double weightKg = Units.Num(Units.KgToDisplay(old.WeightKg), 1) == WeightBox.Text.Trim() ? old.WeightKg : kg;
        double targetKg = Units.Num(Units.KgToDisplay(old.TargetWeightKg), 1) == TargetBox.Text.Trim() ? old.TargetWeightKg : Units.DisplayToKg(target);
        bool weightChanged = weightKg != old.WeightKg;

        UserSettings.Save(u =>
        {
            u.FullName = NameBox.Text.Trim();
            u.PhotoPath = _photoPath;
            u.HeightCm = heightCm;
            u.WeightKg = weightKg;
            u.TargetWeightKg = targetKg;
            u.Goal = Ui.Checked<Goal>(GoalPanel) ?? u.Goal;
        });
        if (weightChanged) Repo.LogWeight(weightKg);

        var user = Session.User!;
        if (RebuildPlanCheck.IsChecked == true && user.WantsReadyWorkoutPlan)
            PlanGenerator.CreateReadyPlan(user.Id, user.Goal, user.Experience, user.TrainingDaysPerWeek);

        ShellView.Current?.RefreshUser();
        Ui.Info(Loc.T("Profile_Saved"));
    }

    private void ShowError(string text)
    {
        ErrorText.Text = text;
        ErrorText.Visibility = Visibility.Visible;
    }

    private void Password_Click(object sender, RoutedEventArgs e)
    {
        var u = Session.User!;
        string? error = null;
        if (!PasswordHasher.Verify(CurrentPwd.Password, u.PasswordHash, u.PasswordSalt)) error = Loc.T("Err_CurrentPassword");
        else if (NewPwd.Password.Length < 6) error = Loc.T("Err_PasswordShort");
        else if (NewPwd.Password != ConfirmPwd.Password) error = Loc.T("Err_PasswordMismatch");

        PwdMessage.Visibility = Visibility.Visible;
        if (error != null)
        {
            PwdMessage.Text = error;
            PwdMessage.Foreground = ThemeManager.Brush("Danger");
            return;
        }
        // New random salt + PBKDF2 hash
        var (hash, salt) = PasswordHasher.Hash(NewPwd.Password);
        UserSettings.Save(x => { x.PasswordHash = hash; x.PasswordSalt = salt; });
        CurrentPwd.Clear(); NewPwd.Clear(); ConfirmPwd.Clear();
        PwdMessage.Text = Loc.T("Profile_PasswordChanged");
        PwdMessage.Foreground = ThemeManager.Brush("Success");
    }
}
