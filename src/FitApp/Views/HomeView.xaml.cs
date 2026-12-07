using System.Windows;
using System.Windows.Controls;
using FitApp.Data;
using FitApp.Models;
using FitApp.Services;
using Microsoft.EntityFrameworkCore;

namespace FitApp.Views;

/// <summary>Home: greeting, three ways to train, today's calories and water, recent workouts.</summary>
public partial class HomeView : UserControl
{
    private record RecentItem(string Title, string Stats, string Notes)
    {
        public Visibility NotesVisibility => string.IsNullOrWhiteSpace(Notes) ? Visibility.Collapsed : Visibility.Visible;
    }

    private PlannedWorkout? _planned;

    public HomeView()
    {
        InitializeComponent();
        Load();
    }

    private void Load()
    {
        var user = Session.User!;
        int hour = DateTime.Now.Hour;
        string first = user.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? user.FullName;
        Greeting.Text = Loc.F(hour < 12 ? "Home_GoodMorning" : hour < 18 ? "Home_GoodAfternoon" : "Home_GoodEvening", first);
        DateText.Text = $"{Loc.T("Day_" + DateTime.Today.DayOfWeek)}, {Loc.Date(DateTime.Today)}";

        using var db = new AppDbContext();

        // Today's planned workout (skipped if it was already done today)
        _planned = db.PlannedWorkouts.Include(p => p.WorkoutTemplate).ThenInclude(t => t!.Exercises).ThenInclude(e => e.Exercise).ThenInclude(e => e!.Texts)
            .FirstOrDefault(p => p.UserId == user.Id && p.Date == DateTime.Today);
        bool doneToday = _planned != null && db.WorkoutSessions.Any(s => s.PlannedWorkoutId == _planned.Id);
        if (_planned?.WorkoutTemplate == null)
        {
            PlannedText.Text = Loc.T("Home_NoPlanToday");
            StartPlannedButton.Content = Loc.T("Home_OpenCalendar");
        }
        else if (doneToday)
        {
            PlannedText.Text = $"✓ {_planned.WorkoutTemplate.Name} — {Loc.T("Home_DoneToday")}";
            StartPlannedButton.IsEnabled = false;
        }
        else
        {
            PlannedText.Text = $"{_planned.WorkoutTemplate.Name}\n{Loc.F("Home_ExerciseCount", _planned.WorkoutTemplate.Exercises.Count)}";
        }

        // Saved workouts
        var templates = Repo.Templates(db);
        TemplateCombo.ItemsSource = templates;
        TemplateCombo.SelectedIndex = templates.Count > 0 ? 0 : -1;
        TemplateCombo.Visibility = templates.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        NoTemplatesText.Visibility = templates.Count > 0 ? Visibility.Collapsed : Visibility.Visible;
        StartSavedButton.IsEnabled = templates.Count > 0;

        // Calories and water
        var targets = NutritionCalculator.For(user);
        var totals = Repo.Totals(Repo.Meals(db, DateTime.Today));
        CaloriesText.Text = $"{Units.Num(totals.Kcal)} / {Units.Num(targets.Kcal)} {Loc.T("Unit_Kcal")}";
        CaloriesBar.Maximum = targets.Kcal;
        CaloriesBar.Value = Math.Min(totals.Kcal, targets.Kcal);
        MacrosText.Text = Loc.F("Home_MacrosLine", Units.Num(totals.Protein), targets.Protein, Units.Num(totals.Carbs), targets.Carbs, Units.Num(totals.Fat), targets.Fat);
        int water = db.WaterEntries.Where(w => w.UserId == user.Id && w.Date == DateTime.Today).Sum(w => (int?)w.Ml) ?? 0;
        WaterText.Text = $"{water} / {targets.WaterMl} {Loc.T("Unit_Ml")}";
        WaterBar.Maximum = targets.WaterMl;
        WaterBar.Value = Math.Min(water, targets.WaterMl);

        // Recent workouts with their notes
        var recent = db.WorkoutSessions.Include(s => s.Exercises).ThenInclude(e => e.Sets)
            .Where(s => s.UserId == user.Id).OrderByDescending(s => s.StartedAt).Take(6).ToList();
        RecentList.ItemsSource = recent.Select(s => new RecentItem(
            $"{s.Name} · {Loc.DateShort(s.StartedAt)}",
            $"{Display.Minutes(s.DurationSeconds)} · {Loc.F("Fmt_Sets", Repo.SetCount(s))} · {Units.FormatWeight(Repo.Volume(s))}",
            s.Notes)).ToList();
        NoRecentText.Visibility = recent.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void StartPlanned_Click(object sender, RoutedEventArgs e)
    {
        if (_planned?.WorkoutTemplate == null) { ShellView.Current?.Go("Calendar"); return; }
        ShellView.Current?.StartWorkout(WorkoutSessionView.FromTemplate(_planned.WorkoutTemplate, _planned.Id));
    }

    private void StartSaved_Click(object sender, RoutedEventArgs e)
    {
        if (TemplateCombo.SelectedItem is WorkoutTemplate t)
            ShellView.Current?.StartWorkout(WorkoutSessionView.FromTemplate(t));
    }

    private void StartEmpty_Click(object sender, RoutedEventArgs e)
        => ShellView.Current?.StartWorkout(new WorkoutSessionView(Loc.T("Home_EmptyWorkout"), []));

    private void Water_Click(object sender, RoutedEventArgs e)
    {
        Repo.AddWater(int.Parse((string)((Button)sender).Tag));
        Load();
    }

    private void LogFood_Click(object sender, RoutedEventArgs e) => ShellView.Current?.Go("Nutrition");
}
