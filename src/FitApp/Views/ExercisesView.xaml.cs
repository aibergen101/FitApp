using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using FitApp.Data;
using FitApp.Models;
using FitApp.Services;

namespace FitApp.Views;

/// <summary>Exercise library grouped by muscle, with technique steps, tips, mistakes and a looping video.</summary>
public partial class ExercisesView : UserControl
{
    private record Item(Exercise Exercise, string Name, string Group);

    private List<Item> _all = new();
    private MuscleGroup? _filter;

    public ExercisesView()
    {
        InitializeComponent();
        var all = new RadioButton { Style = (Style)FindResource("Chip"), GroupName = "eg", Content = Loc.T("Common_All"), IsChecked = true };
        all.Checked += (_, _) => { _filter = null; Refresh(); };
        GroupPanel.Children.Add(all);
        foreach (var g in Enum.GetValues<MuscleGroup>())
        {
            var rb = new RadioButton { Style = (Style)FindResource("Chip"), GroupName = "eg", Content = Loc.Enum(g) };
            rb.Checked += (_, _) => { _filter = g; Refresh(); };
            GroupPanel.Children.Add(rb);
        }
        LoadData();
    }

    private void LoadData(int? selectId = null)
    {
        using var db = new AppDbContext();
        _all = Repo.Exercises(db).Select(e => new Item(e, Display.Name(e), Loc.Enum(e.MuscleGroup)))
            .OrderBy(i => i.Exercise.MuscleGroup).ThenBy(i => i.Exercise.IsCustom).ThenBy(i => i.Name).ToList();
        Refresh(selectId);
    }

    private void Refresh(int? selectId = null)
    {
        var items = _all.Where(i => _filter == null || i.Exercise.MuscleGroup == _filter).ToList();
        var view = new ListCollectionView(items);
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Item.Group)));
        List.ItemsSource = view;
        List.SelectedItem = items.FirstOrDefault(i => i.Exercise.Id == selectId) ?? items.FirstOrDefault();
    }

    private void List_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (List.SelectedItem is not Item item) { Detail.Visibility = Visibility.Hidden; return; }
        Detail.Visibility = Visibility.Visible;
        var ex = item.Exercise;
        var text = Display.Text(ex);
        NameText.Text = text.Name;
        MetaText.Text = $"{Loc.Enum(ex.MuscleGroup)} · {ex.Equipment}" + (ex.IsCustom ? $" · {Loc.T("Exercises_Custom")}" : "");
        Video.SourcePath = Display.VideoPath(ex);
        StepsList.ItemsSource = Lines(text.Steps).Select((t, i) => new { Number = i + 1, Text = t }).ToList();
        TipsList.ItemsSource = Lines(text.Tips);
        MistakesList.ItemsSource = Lines(text.Mistakes);
        DeleteButton.Visibility = ex.IsCustom ? Visibility.Visible : Visibility.Collapsed;
    }

    private static List<string> Lines(string s) => s.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    private void AddCustom_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new CustomExerciseWindow();
        if (dlg.ShowDialog() == true && dlg.Created != null) LoadData(dlg.Created.Id);
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (List.SelectedItem is not Item item || !item.Exercise.IsCustom) return;
        if (!Ui.Confirm(Loc.T("Exercises_DeleteConfirm"))) return;
        using var db = new AppDbContext();
        var ex = db.Exercises.Find(item.Exercise.Id);
        if (ex != null) { db.Exercises.Remove(ex); db.SaveChanges(); }
        LoadData();
    }
}
