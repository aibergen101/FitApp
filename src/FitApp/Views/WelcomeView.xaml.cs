using System.Windows;
using System.Windows.Controls;
using FitApp.Models;
using FitApp.Services;

namespace FitApp.Views;

public partial class WelcomeView : UserControl
{
    public WelcomeView()
    {
        InitializeComponent();
        Intro.SourcePath = Path.Combine(AppContext.BaseDirectory, "Assets", "Videos", "intro.mp4");
    }

    private void Lang_Click(object sender, RoutedEventArgs e)
    {
        var lang = Enum.Parse<AppLanguage>((string)((Button)sender).Tag);
        Loc.Apply(lang);
        AppSettings.LastLanguage = lang;
    }

    private void SignUp_Click(object sender, RoutedEventArgs e) => Navigator.Go(new SignUpView());

    private void LogIn_Click(object sender, RoutedEventArgs e) => Navigator.Go(new LoginView());
}
