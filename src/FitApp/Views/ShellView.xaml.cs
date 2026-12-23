using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FitApp.Services;

namespace FitApp.Views;

/// <summary>The main app layout after login: side navigation and the current page.</summary>
public partial class ShellView : UserControl, IDisposable
{
    public static ShellView? Current { get; private set; }

    /// <summary>The running workout (kept alive while the user looks at other pages).</summary>
    public WorkoutSessionView? ActiveWorkout { get; private set; }

    private string _page = "Home";
    private bool _navigating;

    public ShellView()
    {
        InitializeComponent();
        Current = this;
        Loc.LanguageChanged += Reload;
        ThemeManager.ThemeChanged += Reload;
        RefreshUser();
        Go("Home");
    }

    public void Dispose()
    {
        Loc.LanguageChanged -= Reload;
        ThemeManager.ThemeChanged -= Reload;
        if (Current == this) Current = null;
    }

    /// <summary>Updates the name and photo in the side bar.</summary>
    public void RefreshUser()
    {
        var u = Session.User!;
        UserName.Text = u.FullName;
        Initials.Text = string.Concat(u.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(p => char.ToUpper(p[0])));
        if (!string.IsNullOrEmpty(u.PhotoPath) && File.Exists(u.PhotoPath))
        {
            PhotoEllipse.Fill = new ImageBrush(LoadImage(u.PhotoPath)) { Stretch = Stretch.UniformToFill };
            PhotoEllipse.Visibility = Visibility.Visible;
        }
        else PhotoEllipse.Visibility = Visibility.Collapsed;
    }

    public static BitmapImage LoadImage(string path)
    {
        var img = new BitmapImage();
        img.BeginInit();
        img.CacheOption = BitmapCacheOption.OnLoad; // don't lock the file
        img.UriSource = new Uri(path);
        img.EndInit();
        return img;
    }

    /// <summary>Re-creates the current page so code-generated text and chart colors follow the new language/theme.</summary>
    private void Reload() => Go(_page);

    public void Go(string page, object? parameter = null)
    {
        _page = page;
        UserControl view = page switch
        {
            "Workout" => ActiveWorkout ?? (UserControl)new HomeView(),
            "Exercises" => new ExercisesView(),
            "Calendar" => new CalendarView(parameter as DateTime?),
            "Nutrition" => new NutritionView(),
            "Calculator" => new CalculatorView(),
            "Progress" => new ProgressView(),
            "Profile" => new ProfileView(),
            "Settings" => new SettingsView(),
            _ => new HomeView(),
        };
        if (page == "Workout" && ActiveWorkout == null) _page = "Home";
        PageHost.Content = view;

        _navigating = true;
        foreach (var rb in NavPanel.Children.OfType<RadioButton>())
            rb.IsChecked = (string)rb.Tag == _page;
        _navigating = false;
    }

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (_navigating) return;
        Go((string)((RadioButton)sender).Tag);
    }

    /// <summary>Starts a workout session and shows it.</summary>
    public void StartWorkout(WorkoutSessionView session)
    {
        if (ActiveWorkout != null && !Ui.Confirm(Loc.T("Workout_ReplaceRunning"))) return;
        ActiveWorkout?.Stop();
        ActiveWorkout = session;
        NavWorkout.Visibility = Visibility.Visible;
        Go("Workout");
    }

    /// <summary>Called when a workout is finished or discarded.</summary>
    public void EndWorkout(string nextPage = "Home")
    {
        ActiveWorkout = null;
        NavWorkout.Visibility = Visibility.Collapsed;
        Go(nextPage);
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        if (!Ui.Confirm(Loc.T(ActiveWorkout != null ? "Workout_DiscardOnLogout" : "Logout_Confirm"), Loc.T("Nav_Logout"))) return;
        ActiveWorkout?.Stop();
        Session.User = null;
        Navigator.Go(new WelcomeView());
    }
}
