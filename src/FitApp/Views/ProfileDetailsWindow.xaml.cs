using System.Windows;
using System.Windows.Controls;
using FitApp.Models;
using FitApp.Services;

namespace FitApp.Views;

/// <summary>The rarely changed profile answers in a small window. Save stores them right away, Cancel changes nothing.</summary>
public partial class ProfileDetailsWindow : Window
{
    public ProfileDetailsWindow()
    {
        InitializeComponent();
        Owner = Application.Current.MainWindow;
        FlowDirection = Loc.Flow;
        MaxHeight = SystemParameters.WorkArea.Height; // the fields scroll on a small screen

        var u = Session.User!;
        Ui.FillChips(SexPanel, "psex", u.Sex);
        BirthPicker.SelectedDate = u.BirthDate;
        Ui.FillChips(ExperiencePanel, "pexp", u.Experience);
        Ui.FillChips(ActivityPanel, "pact", u.ActivityLevel);
        for (int d = 2; d <= 6; d++)
            DaysPanel.Children.Add(new RadioButton { Style = (Style)FindResource("Chip"), GroupName = "pdays", Tag = d.ToString(), Content = d.ToString(), IsChecked = d == u.TrainingDaysPerWeek });
        Ui.Check(WorkoutPrefPanel, u.WantsReadyWorkoutPlan ? "ready" : "own");
        Ui.Check(MealPrefPanel, u.WantsReadyMealPlan ? "ready" : "own");
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        int age = new User { BirthDate = BirthPicker.SelectedDate ?? DateTime.Today }.Age;
        if (age < 10 || age > 100)
        {
            ErrorText.Text = Loc.T("Err_BirthDate");
            ErrorText.Visibility = Visibility.Visible;
            return;
        }

        UserSettings.Save(u =>
        {
            u.Sex = Ui.Checked<Sex>(SexPanel) ?? u.Sex;
            u.BirthDate = BirthPicker.SelectedDate ?? u.BirthDate;
            u.Experience = Ui.Checked<Experience>(ExperiencePanel) ?? u.Experience;
            u.ActivityLevel = Ui.Checked<ActivityLevel>(ActivityPanel) ?? u.ActivityLevel;
            u.TrainingDaysPerWeek = int.TryParse(Ui.CheckedTag(DaysPanel), out var d) ? d : u.TrainingDaysPerWeek;
            u.WantsReadyWorkoutPlan = Ui.CheckedTag(WorkoutPrefPanel) == "ready";
            u.WantsReadyMealPlan = Ui.CheckedTag(MealPrefPanel) == "ready";
        });
        DialogResult = true;
    }
}
