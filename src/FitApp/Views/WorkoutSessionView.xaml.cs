using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using FitApp.Data;
using FitApp.Models;
using FitApp.Services;
using FitApp.ViewModels;

namespace FitApp.Views;

/// <summary>A running workout: timer, set table per exercise, add/remove exercises, notes, save as template, finish.</summary>
public partial class WorkoutSessionView : UserControl
{
    private readonly ObservableCollection<SessionExerciseVm> _exercises = new();
    private readonly Stopwatch _watch = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly DateTime _startedAt = DateTime.Now;
    private readonly int? _plannedWorkoutId;

    /// <summary>Starts a workout from a list of exercises with default sets/reps.</summary>
    public WorkoutSessionView(string name, IEnumerable<(Exercise exercise, int sets, int reps)> exercises, int? plannedWorkoutId = null)
    {
        InitializeComponent();
        _plannedWorkoutId = plannedWorkoutId;
        NameBox.Text = name;
        foreach (var (exercise, sets, reps) in exercises)
        {
            var vm = new SessionExerciseVm(exercise);
            for (int i = 0; i < Math.Max(sets, 1); i++) vm.AddSet(reps.ToString());
            _exercises.Add(vm);
        }
        ExerciseList.ItemsSource = _exercises;
        _exercises.CollectionChanged += (_, _) => UpdateEmpty();
        UpdateEmpty();

        _timer.Tick += (_, _) => TimerText.Text = Display.Duration((int)_watch.Elapsed.TotalSeconds);
        _watch.Start();
        _timer.Start();
    }

    public static WorkoutSessionView FromTemplate(WorkoutTemplate t, int? plannedId = null)
        => new(t.Name, t.Exercises.OrderBy(e => e.Order).Where(e => e.Exercise != null).Select(e => (e.Exercise!, e.Sets, e.Reps)), plannedId);

    public void Stop()
    {
        _timer.Stop();
        _watch.Stop();
    }

    private void UpdateEmpty() => EmptyText.Visibility = _exercises.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

    private void Pause_Click(object sender, RoutedEventArgs e)
    {
        if (_watch.IsRunning) { _watch.Stop(); PauseButton.Content = Loc.T("Workout_Resume"); }
        else { _watch.Start(); PauseButton.Content = Loc.T("Workout_Pause"); }
    }

    private void AddExercise_Click(object sender, RoutedEventArgs e)
    {
        var picked = ExercisePicker.Pick();
        if (picked == null) return;
        var vm = new SessionExerciseVm(picked);
        for (int i = 0; i < 3; i++) vm.AddSet("10");
        _exercises.Add(vm);
    }

    private void RemoveExercise_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).Tag is SessionExerciseVm vm) _exercises.Remove(vm);
    }

    private void AddSet_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).Tag is SessionExerciseVm vm) vm.AddSet();
    }

    private void RemoveSet_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).Tag is not SetVm set) return;
        foreach (var ex in _exercises)
            if (ex.Sets.Remove(set)) break;
    }

    private void SaveTemplate_Click(object sender, RoutedEventArgs e)
    {
        if (_exercises.Count == 0) { Ui.Info(Loc.T("Workout_NeedExercise")); return; }
        var name = Ui.Prompt(Loc.T("Workout_TemplateNamePrompt"), NameBox.Text);
        if (string.IsNullOrWhiteSpace(name)) return;

        using var db = new AppDbContext();
        var t = new WorkoutTemplate { UserId = Session.UserId, Name = name };
        int order = 0;
        foreach (var ex in _exercises)
        {
            int reps = ex.Sets.Select(s => s.RepsValue).FirstOrDefault(r => r > 0);
            t.Exercises.Add(new TemplateExercise { ExerciseId = ex.Exercise.Id, Order = order++, Sets = Math.Max(ex.Sets.Count, 1), Reps = reps > 0 ? reps : 10 });
        }
        db.WorkoutTemplates.Add(t);
        db.SaveChanges();
        Ui.Info(Loc.F("Workout_TemplateSaved", name));
    }

    private void Finish_Click(object sender, RoutedEventArgs e)
    {
        var withSets = _exercises.Where(x => x.Sets.Any(s => s.RepsValue > 0)).ToList();
        if (withSets.Count == 0) { Ui.Info(Loc.T("Workout_NeedSet")); return; }
        Stop();

        using (var db = new AppDbContext())
        {
            var session = new WorkoutSession
            {
                UserId = Session.UserId,
                Name = string.IsNullOrWhiteSpace(NameBox.Text) ? Loc.T("Home_EmptyWorkout") : NameBox.Text.Trim(),
                StartedAt = _startedAt,
                DurationSeconds = Math.Max(1, (int)_watch.Elapsed.TotalSeconds),
                Notes = NotesBox.Text.Trim(),
                PlannedWorkoutId = _plannedWorkoutId,
            };
            int order = 0;
            foreach (var ex in withSets)
            {
                var se = new SessionExercise { ExerciseId = ex.Exercise.Id, Order = order++ };
                int n = 1;
                foreach (var s in ex.Sets.Where(s => s.RepsValue > 0))
                    se.Sets.Add(new SetEntry { SetNumber = n++, Reps = s.RepsValue, WeightKg = Math.Round(s.WeightKg, 3) });
                session.Exercises.Add(se);
            }
            db.WorkoutSessions.Add(session);
            db.SaveChanges();
        }

        Ui.Info(Loc.T("Workout_Saved"));
        ShellView.Current?.EndWorkout();
    }

    private void Discard_Click(object sender, RoutedEventArgs e)
    {
        if (!Ui.Confirm(Loc.T("Workout_DiscardConfirm"))) return;
        Stop();
        ShellView.Current?.EndWorkout();
    }
}
