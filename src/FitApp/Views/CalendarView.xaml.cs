using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using FitApp.Data;
using FitApp.Models;
using FitApp.Services;
using Microsoft.EntityFrameworkCore;

namespace FitApp.Views;

/// <summary>
/// Custom month grid (42 day squares, Monday first). The standard WPF Calendar can't show text inside a day,
/// so each square is built here: planned workout, ✓ when done, or "Missed" for a past plan never done.
/// </summary>
public partial class CalendarView : UserControl
{
    private DateTime _month;
    private DateTime _selected;
    private List<PlannedWorkout> _plans = new();
    private List<WorkoutSession> _sessions = new();

    public CalendarView(DateTime? select = null)
    {
        InitializeComponent();
        _selected = (select ?? DateTime.Today).Date;
        _month = new DateTime(_selected.Year, _selected.Month, 1);
        foreach (var d in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday })
            DayNames.Children.Add(new TextBlock { Text = Loc.DayShort(d), Style = (Style)FindResource("Sub"), HorizontalAlignment = HorizontalAlignment.Center, FontWeight = FontWeights.SemiBold });
        Build();
    }

    private static DateTime GridStart(DateTime month) => month.AddDays(-(((int)month.DayOfWeek + 6) % 7));

    private bool IsDone(PlannedWorkout p) => _sessions.Any(s => s.PlannedWorkoutId == p.Id);

    private void Build()
    {
        MonthText.Text = $"{Loc.MonthName(_month.Month)} {_month.Year}";
        var start = GridStart(_month);
        var end = start.AddDays(42);

        using (var db = new AppDbContext())
        {
            _plans = db.PlannedWorkouts.Include(p => p.WorkoutTemplate).ThenInclude(t => t!.Exercises).ThenInclude(e => e.Exercise).ThenInclude(e => e!.Texts)
                .Where(p => p.UserId == Session.UserId && p.Date >= start && p.Date < end).ToList();
            _sessions = Repo.Sessions(db, start, end);
        }

        DaysGrid.Children.Clear();
        for (int i = 0; i < 42; i++)
        {
            var date = start.AddDays(i);
            DaysGrid.Children.Add(BuildDay(date));
        }
        ShowDay(_selected);
    }

    private Border BuildDay(DateTime date)
    {
        bool inMonth = date.Month == _month.Month;
        bool isToday = date == DateTime.Today;
        bool isSelected = date == _selected;

        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = date.Day.ToString(),
            FontWeight = isToday ? FontWeights.Bold : FontWeights.Normal,
            Foreground = isToday ? ThemeManager.Brush("Accent") : ThemeManager.Brush(inMonth ? "Text" : "Subtext"),
        });

        foreach (var p in _plans.Where(p => p.Date == date))
        {
            string name = p.WorkoutTemplate?.Name ?? "?";
            string text; string color;
            if (IsDone(p)) { text = "✓ " + name; color = "Success"; }
            else if (date < DateTime.Today) { text = $"{Loc.T("Cal_Missed")}: {name}"; color = "Danger"; }
            else { text = name; color = "Accent"; }
            stack.Children.Add(MakeTag(text, color));
        }
        foreach (var s in _sessions.Where(s => s.StartedAt.Date == date && s.PlannedWorkoutId == null))
            stack.Children.Add(MakeTag("✓ " + s.Name, "Success"));

        var border = new Border
        {
            Margin = new Thickness(2),
            Padding = new Thickness(6, 4, 6, 4),
            CornerRadius = (CornerRadius)FindResource("ControlRadius"),
            Background = ThemeManager.Brush(isSelected ? "Hover" : "Surface2"),
            BorderBrush = ThemeManager.Brush(isSelected ? "Accent" : "Border"),
            BorderThickness = new Thickness(isSelected ? 2 : 1),
            Opacity = inMonth ? 1 : 0.5,
            Cursor = Cursors.Hand,
            Child = stack,
            ClipToBounds = true,
        };
        border.MouseLeftButtonUp += (_, _) => { _selected = date; if (date.Month != _month.Month) _month = new DateTime(date.Year, date.Month, 1); Build(); };
        return border;
    }

    private static TextBlock MakeTag(string text, string color) => new()
    {
        Text = text,
        FontSize = 11,
        TextWrapping = TextWrapping.NoWrap,
        TextTrimming = TextTrimming.CharacterEllipsis,
        Foreground = ThemeManager.Brush(color),
        Margin = new Thickness(0, 2, 0, 0),
    };

    private void ShowDay(DateTime date)
    {
        SideDate.Text = $"{Loc.T("Day_" + date.DayOfWeek)}, {Loc.Date(date)}";
        bool futureOrToday = date >= DateTime.Today;

        // Planned workouts
        PlannedList.Children.Clear();
        var plans = _plans.Where(p => p.Date == date).ToList();
        NoPlanText.Visibility = plans.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var p in plans)
        {
            var row = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
            bool done = IsDone(p);
            if (futureOrToday && !done)
            {
                var remove = new Button { Content = Loc.T("Cal_Remove"), Style = (Style)FindResource("GhostButton"), Foreground = ThemeManager.Brush("Danger") };
                remove.Click += (_, _) => RemovePlan(p.Id);
                DockPanel.SetDock(remove, Dock.Right);
                row.Children.Add(remove);
            }
            if (date == DateTime.Today && !done && p.WorkoutTemplate != null)
            {
                var start = new Button { Content = Loc.T("Cal_StartToday"), VerticalAlignment = VerticalAlignment.Center, Padding = new Thickness(10, 5, 10, 5), Margin = new Thickness(6, 0, 0, 0) };
                start.Click += (_, _) => ShellView.Current?.StartWorkout(WorkoutSessionView.FromTemplate(p.WorkoutTemplate, p.Id));
                DockPanel.SetDock(start, Dock.Right);
                row.Children.Add(start);
            }
            string status = done ? "✓ " : (date < DateTime.Today ? Loc.T("Cal_Missed") + ": " : "");
            var info = new StackPanel();
            info.Children.Add(new TextBlock { Text = status + (p.WorkoutTemplate?.Name ?? "?"), FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
            if (p.WorkoutTemplate != null)
                info.Children.Add(new TextBlock
                {
                    Text = string.Join(", ", p.WorkoutTemplate.Exercises.OrderBy(e => e.Order).Where(e => e.Exercise != null).Select(e => $"{Display.Name(e.Exercise!)} {e.Sets}×{e.Reps}")),
                    Style = (Style)FindResource("Sub"), FontSize = 12,
                });
            row.Children.Add(info);
            PlannedList.Children.Add(row);
        }

        // Plan a workout (today and later only)
        PlanSection.Visibility = futureOrToday ? Visibility.Visible : Visibility.Collapsed;
        if (futureOrToday)
        {
            using var db = new AppDbContext();
            var templates = Repo.Templates(db);
            TemplateCombo.ItemsSource = templates;
            TemplateCombo.SelectedIndex = templates.Count > 0 ? 0 : -1;
            TemplateCombo.Visibility = templates.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            NoTemplatesText.Visibility = templates.Count > 0 ? Visibility.Collapsed : Visibility.Visible;
            PlanButton.IsEnabled = templates.Count > 0;
        }

        // Finished workouts
        FinishedList.Children.Clear();
        var done2 = _sessions.Where(s => s.StartedAt.Date == date).OrderBy(s => s.StartedAt).ToList();
        NoFinishedText.Visibility = done2.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var s in done2)
        {
            var card = new Border
            {
                Background = ThemeManager.Brush("Surface2"), CornerRadius = (CornerRadius)FindResource("ControlRadius"), Padding = new Thickness(12), Margin = new Thickness(0, 6, 0, 0),
            };
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = "✓ " + s.Name, FontWeight = FontWeights.SemiBold, Foreground = ThemeManager.Brush("Success") });
            sp.Children.Add(new TextBlock
            {
                Text = $"{Loc.T("Cal_Duration")}: {Display.Duration(s.DurationSeconds)} · {Loc.F("Fmt_Sets", Repo.SetCount(s))} · {Loc.T("Cal_Volume")}: {Units.FormatWeight(Repo.Volume(s))}",
                Style = (Style)FindResource("Sub"),
            });
            foreach (var ex in s.Exercises.OrderBy(e => e.Order))
            {
                string sets = string.Join("  ", ex.Sets.OrderBy(x => x.SetNumber).Select(x => $"{x.Reps}×{Units.Num(Units.KgToDisplay(x.WeightKg), 1)}"));
                sp.Children.Add(new TextBlock { Text = $"• {(ex.Exercise != null ? Display.Name(ex.Exercise) : "?")}: {sets} {Units.WeightLabel}", FontSize = 12, Margin = new Thickness(0, 3, 0, 0) });
            }
            if (!string.IsNullOrWhiteSpace(s.Notes))
                sp.Children.Add(new TextBlock { Text = $"{Loc.T("Workout_Notes")}: {s.Notes}", FontStyle = FontStyles.Italic, Style = (Style)FindResource("Sub"), Margin = new Thickness(0, 6, 0, 0) });
            card.Child = sp;
            FinishedList.Children.Add(card);
        }
    }

    private void Plan_Click(object sender, RoutedEventArgs e)
    {
        if (TemplateCombo.SelectedItem is not WorkoutTemplate t) return;
        using (var db = new AppDbContext())
        {
            db.PlannedWorkouts.Add(new PlannedWorkout { UserId = Session.UserId, Date = _selected, WorkoutTemplateId = t.Id });
            db.SaveChanges();
        }
        Build();
    }

    private void RemovePlan(int id)
    {
        using (var db = new AppDbContext())
        {
            var p = db.PlannedWorkouts.Find(id);
            if (p != null) { db.PlannedWorkouts.Remove(p); db.SaveChanges(); }
        }
        Build();
    }

    private void Prev_Click(object sender, RoutedEventArgs e) { _month = _month.AddMonths(-1); Build(); }
    private void Next_Click(object sender, RoutedEventArgs e) { _month = _month.AddMonths(1); Build(); }
    private void Today_Click(object sender, RoutedEventArgs e) { _selected = DateTime.Today; _month = new DateTime(_selected.Year, _selected.Month, 1); Build(); }
}
