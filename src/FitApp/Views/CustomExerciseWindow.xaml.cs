using System.Windows;
using FitApp.Data;
using FitApp.Models;
using FitApp.Services;
using Microsoft.Win32;

namespace FitApp.Views;

/// <summary>Lets the user add their own exercise (with an optional video file).</summary>
public partial class CustomExerciseWindow : Window
{
    public Exercise? Created { get; private set; }

    public CustomExerciseWindow()
    {
        InitializeComponent();
        FlowDirection = Loc.Flow;
        Owner = Application.Current.MainWindow;
        Ui.FillChips(GroupPanel, "cg", MuscleGroup.Chest);
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "Video (*.mp4;*.wmv;*.avi)|*.mp4;*.wmv;*.avi" };
        if (dlg.ShowDialog(this) == true) VideoBox.Text = dlg.FileName;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameBox.Text))
        {
            ErrorText.Text = Loc.T("Err_NameRequired");
            ErrorText.Visibility = Visibility.Visible;
            return;
        }

        string? video = null;
        if (File.Exists(VideoBox.Text))
        {
            // Copy the video into the app's data folder so it keeps working if the original is moved.
            var dir = Path.Combine(AppDbContext.DataFolder, "videos");
            Directory.CreateDirectory(dir);
            video = Path.Combine(dir, $"{Guid.NewGuid():N}{Path.GetExtension(VideoBox.Text)}");
            File.Copy(VideoBox.Text, video);
        }

        var ex = new Exercise
        {
            IsCustom = true,
            UserId = Session.UserId,
            MuscleGroup = Ui.Checked<MuscleGroup>(GroupPanel) ?? MuscleGroup.Chest,
            Equipment = EquipmentBox.Text.Trim(),
            CustomVideoPath = video,
        };
        ex.Texts.Add(new ExerciseText
        {
            Lang = "en",
            Name = NameBox.Text.Trim(),
            Steps = StepsBox.Text.Trim(),
            Tips = TipsBox.Text.Trim(),
            Mistakes = MistakesBox.Text.Trim(),
        });
        using var db = new AppDbContext();
        db.Exercises.Add(ex);
        db.SaveChanges();
        Created = ex;
        DialogResult = true;
    }
}
