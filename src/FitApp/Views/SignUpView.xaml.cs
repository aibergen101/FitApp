using System.Windows;
using System.Windows.Controls;
using FitApp.Data;
using FitApp.Models;
using FitApp.Services;

namespace FitApp.Views;

/// <summary>Sign up: five short steps with questions about the user, their goal, experience and preferences.</summary>
public partial class SignUpView : UserControl
{
    private int _step = 1;
    private WeightUnit _weightUnit = WeightUnit.Kg;
    private HeightUnit _heightUnit = HeightUnit.Cm;

    public SignUpView()
    {
        InitializeComponent();
        Ui.FillChips(SexPanel, "sex", Sex.Male);
        Ui.FillChips(WeightUnitPanel, "wu", WeightUnit.Kg, u => { ConvertWeights(u); });
        Ui.FillChips(HeightUnitPanel, "hu", HeightUnit.Cm, u => { ConvertHeight(u); });
        Ui.FillChips(GoalPanel, "goal", Goal.BuildMuscle);
        Ui.FillChips(ExperiencePanel, "exp", Experience.Beginner);
        Ui.FillChips(ActivityPanel, "act", ActivityLevel.Moderate);
        for (int d = 2; d <= 6; d++)
            DaysPanel.Children.Add(new RadioButton { Style = (Style)FindResource("Chip"), GroupName = "days", Tag = d.ToString(), Content = d.ToString(), IsChecked = d == 3 });
        BirthPicker.SelectedDate = new DateTime(2000, 1, 1);
        BirthPicker.DisplayDateEnd = DateTime.Today;
        UpdateUnitLabels();
        ShowStep();
    }

    private void ConvertWeights(WeightUnit unit)
    {
        if (unit == _weightUnit) return;
        foreach (var box in new[] { WeightBox, TargetBox })
            if (Units.TryParse(box.Text, out double v))
                box.Text = Units.Num(unit == WeightUnit.Lb ? v / Units.KgPerLb : v * Units.KgPerLb, 1);
        _weightUnit = unit;
        UpdateUnitLabels();
    }

    private void ConvertHeight(HeightUnit unit)
    {
        if (unit == _heightUnit) return;
        if (Units.TryParse(HeightBox.Text, out double v))
            HeightBox.Text = Units.Num(unit == HeightUnit.In ? v / Units.CmPerIn : v * Units.CmPerIn, 1);
        _heightUnit = unit;
        UpdateUnitLabels();
    }

    private void UpdateUnitLabels()
    {
        string w = Loc.T(_weightUnit == WeightUnit.Kg ? "Unit_Kg" : "Unit_Lb");
        string h = Loc.T(_heightUnit == HeightUnit.Cm ? "Unit_Cm" : "Unit_In");
        HeightLabel.Text = $"{Loc.T("Field_Height")} ({h})";
        WeightLabel.Text = $"{Loc.T("Field_Weight")} ({w})";
        TargetLabel.Text = $"{Loc.T("Field_TargetWeight")} ({w})";
    }

    private double ToKg(double v) => _weightUnit == WeightUnit.Kg ? v : v * Units.KgPerLb;
    private double ToCm(double v) => _heightUnit == HeightUnit.Cm ? v : v * Units.CmPerIn;

    private void ShowStep()
    {
        Step1.Visibility = _step == 1 ? Visibility.Visible : Visibility.Collapsed;
        Step2.Visibility = _step == 2 ? Visibility.Visible : Visibility.Collapsed;
        Step3.Visibility = _step == 3 ? Visibility.Visible : Visibility.Collapsed;
        Step4.Visibility = _step == 4 ? Visibility.Visible : Visibility.Collapsed;
        Step5.Visibility = _step == 5 ? Visibility.Visible : Visibility.Collapsed;
        StepText.Text = Loc.F("SignUp_Step", _step, 5);
        StepProgress.Value = _step;
        NextButton.Content = Loc.T(_step == 5 ? "SignUp_Finish" : "Common_Next");
        ErrorText.Visibility = Visibility.Collapsed;
        if (_step == 3 && string.IsNullOrWhiteSpace(TargetBox.Text)) TargetBox.Text = WeightBox.Text;
        if (_step == 5) ShowTargets();
    }

    private void ShowTargets()
    {
        var t = NutritionCalculator.Calculate(Ui.Checked<Sex>(SexPanel) ?? Sex.Male, Age(), HeightCm(), WeightKg(),
            Ui.Checked<ActivityLevel>(ActivityPanel) ?? ActivityLevel.Moderate, Ui.Checked<Goal>(GoalPanel) ?? Goal.Maintain);
        TargetsText.Text = Loc.F("SignUp_TargetsLine", t.Kcal, t.Protein, t.Carbs, t.Fat, t.WaterMl);
    }

    private int Age()
    {
        var b = BirthPicker.SelectedDate ?? new DateTime(2000, 1, 1);
        return new User { BirthDate = b }.Age;
    }

    private double HeightCm() => Units.TryParse(HeightBox.Text, out var v) ? ToCm(v) : 0;
    private double WeightKg() => Units.TryParse(WeightBox.Text, out var v) ? ToKg(v) : 0;

    private string? Validate()
    {
        switch (_step)
        {
            case 1:
                if (string.IsNullOrWhiteSpace(NameBox.Text)) return Loc.T("Err_NameRequired");
                string username = UsernameBox.Text.Trim().ToLowerInvariant();
                if (username.Length < 3) return Loc.T("Err_UsernameShort");
                using (var db = new AppDbContext())
                    if (db.Users.Any(u => u.Username == username)) return Loc.T("Err_UsernameTaken");
                if (PasswordBox.Password.Length < 6) return Loc.T("Err_PasswordShort");
                if (PasswordBox.Password != ConfirmBox.Password) return Loc.T("Err_PasswordMismatch");
                break;
            case 2:
                if (BirthPicker.SelectedDate == null || Age() < 10 || Age() > 100) return Loc.T("Err_BirthDate");
                if (HeightCm() < 100 || HeightCm() > 250) return Loc.T("Err_Height");
                if (WeightKg() < 30 || WeightKg() > 300) return Loc.T("Err_Weight");
                break;
            case 3:
                if (!Units.TryParse(TargetBox.Text, out var t) || ToKg(t) < 30 || ToKg(t) > 300) return Loc.T("Err_Weight");
                break;
        }
        return null;
    }

    private void Next_Click(object sender, RoutedEventArgs e)
    {
        var error = Validate();
        if (error != null)
        {
            ErrorText.Text = error;
            ErrorText.Visibility = Visibility.Visible;
            return;
        }
        if (_step < 5) { _step++; ShowStep(); return; }
        CreateAccount();
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        if (_step == 1) { Navigator.Go(new WelcomeView()); return; }
        _step--;
        ShowStep();
    }

    private void CreateAccount()
    {
        var (hash, salt) = PasswordHasher.Hash(PasswordBox.Password);
        Units.TryParse(TargetBox.Text, out var target);
        var user = new User
        {
            FullName = NameBox.Text.Trim(),
            Username = UsernameBox.Text.Trim().ToLowerInvariant(),
            PasswordHash = hash,
            PasswordSalt = salt,
            Sex = Ui.Checked<Sex>(SexPanel) ?? Sex.Male,
            BirthDate = BirthPicker.SelectedDate ?? new DateTime(2000, 1, 1),
            HeightCm = HeightCm(),
            WeightKg = WeightKg(),
            TargetWeightKg = ToKg(target),
            Goal = Ui.Checked<Goal>(GoalPanel) ?? Goal.Maintain,
            Experience = Ui.Checked<Experience>(ExperiencePanel) ?? Experience.Beginner,
            ActivityLevel = Ui.Checked<ActivityLevel>(ActivityPanel) ?? ActivityLevel.Moderate,
            TrainingDaysPerWeek = int.TryParse(Ui.CheckedTag(DaysPanel), out var d) ? d : 3,
            WantsReadyWorkoutPlan = Ui.CheckedTag(WorkoutPrefPanel) == "ready",
            WantsReadyMealPlan = Ui.CheckedTag(MealPrefPanel) == "ready",
            WeightUnit = _weightUnit,
            HeightUnit = _heightUnit,
            Language = Loc.Language,
            Theme = ThemeManager.Current,
        };

        using (var db = new AppDbContext())
        {
            db.Users.Add(user);
            db.SaveChanges();
            db.WeightEntries.Add(new WeightEntry { UserId = user.Id, Date = DateTime.Today, WeightKg = user.WeightKg });
            db.SaveChanges();
        }

        if (user.WantsReadyWorkoutPlan)
            PlanGenerator.CreateReadyPlan(user.Id, user.Goal, user.Experience, user.TrainingDaysPerWeek);

        Session.User = user;
        UserSettings.ApplyAll(user);
        Navigator.Go(new ShellView());
    }
}
