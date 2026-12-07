using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using FitApp.Models;
using FitApp.Services;

namespace FitApp.ViewModels;

public abstract class Observable : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    protected void Raise(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>One row of the set table: reps and weight (weight is shown in the user's unit).</summary>
public class SetVm : Observable
{
    private int _number;
    private string _reps = "";
    private string _weight = "";
    private bool _done;

    public int Number { get => _number; set => Set(ref _number, value); }
    public string Reps { get => _reps; set => Set(ref _reps, value); }
    public string Weight { get => _weight; set => Set(ref _weight, value); }
    public bool Done { get => _done; set => Set(ref _done, value); }

    public int RepsValue => int.TryParse(Reps.Trim(), out var r) ? Math.Max(r, 0) : 0;
    public double WeightKg => Units.TryParse(Weight, out var w) ? Units.DisplayToKg(Math.Max(w, 0)) : 0;
}

public class SessionExerciseVm : Observable
{
    public SessionExerciseVm(Exercise exercise)
    {
        Exercise = exercise;
        Sets.CollectionChanged += (_, _) => Renumber();
    }

    public Exercise Exercise { get; }
    public string Name => Display.Name(Exercise);
    public string Group => Loc.Enum(Exercise.MuscleGroup);
    public string WeightHeader => $"{Loc.T("Workout_Weight")} ({Units.WeightLabel})";
    public ObservableCollection<SetVm> Sets { get; } = new();

    public void AddSet(string reps = "", string weight = "")
    {
        var last = Sets.LastOrDefault();
        Sets.Add(new SetVm { Reps = reps != "" ? reps : last?.Reps ?? "10", Weight = weight != "" ? weight : last?.Weight ?? "" });
    }

    private void Renumber()
    {
        for (int i = 0; i < Sets.Count; i++) Sets[i].Number = i + 1;
    }
}
