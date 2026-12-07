using System.Windows;
using System.Windows.Controls;
using FitApp.Data;
using FitApp.Models;
using FitApp.Services;

namespace FitApp.Views;

/// <summary>Dialog to choose an exercise (search + muscle group filter).</summary>
public partial class ExercisePicker : Window
{
    private record Item(Exercise Exercise, string Name, string Detail);

    private readonly List<Item> _all;
    private MuscleGroup? _group;

    public Exercise? Selected { get; private set; }

    public ExercisePicker()
    {
        InitializeComponent();
        FlowDirection = Loc.Flow;
        Owner = Application.Current.MainWindow;
        using (var db = new AppDbContext())
            _all = Repo.Exercises(db)
                .Select(e => new Item(e, Display.Name(e), $"{Loc.Enum(e.MuscleGroup)} · {e.Equipment}"))
                .OrderBy(i => i.Exercise.MuscleGroup).ThenBy(i => i.Name).ToList();

        var all = new RadioButton { Style = (Style)FindResource("Chip"), GroupName = "g", Content = Loc.T("Common_All"), IsChecked = true };
        all.Checked += (_, _) => { _group = null; Refresh(); };
        GroupPanel.Children.Add(all);
        foreach (var g in Enum.GetValues<MuscleGroup>())
        {
            var rb = new RadioButton { Style = (Style)FindResource("Chip"), GroupName = "g", Content = Loc.Enum(g) };
            rb.Checked += (_, _) => { _group = g; Refresh(); };
            GroupPanel.Children.Add(rb);
        }
        Refresh();
        Loaded += (_, _) => SearchBox.Focus();
    }

    public static Exercise? Pick()
    {
        var dlg = new ExercisePicker();
        return dlg.ShowDialog() == true ? dlg.Selected : null;
    }

    private void Refresh()
    {
        string q = SearchBox.Text.Trim();
        List.ItemsSource = _all.Where(i => (_group == null || i.Exercise.MuscleGroup == _group) &&
                                           (q == "" || i.Name.Contains(q, StringComparison.CurrentCultureIgnoreCase))).ToList();
    }

    private void Filter_Changed(object sender, TextChangedEventArgs e) => Refresh();

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        if (List.SelectedItem is not Item item) return;
        Selected = item.Exercise;
        DialogResult = true;
    }

    private void List_DoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e) => Add_Click(sender, e);
}
