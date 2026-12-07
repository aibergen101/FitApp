using System.Windows;
using System.Windows.Controls;
using FitApp.Data;
using FitApp.Services;

namespace FitApp.Views;

public partial class LoginView : UserControl
{
    public LoginView()
    {
        InitializeComponent();
        Loaded += (_, _) => UsernameBox.Focus();
    }

    private void Login_Click(object sender, RoutedEventArgs e)
    {
        string username = UsernameBox.Text.Trim().ToLowerInvariant();
        using var db = new AppDbContext();
        var user = db.Users.FirstOrDefault(u => u.Username == username);
        if (user == null || !PasswordHasher.Verify(PasswordBox.Password, user.PasswordHash, user.PasswordSalt))
        {
            ErrorText.Text = Loc.T("Login_Error");
            ErrorText.Visibility = Visibility.Visible;
            return;
        }
        Session.User = user;
        UserSettings.ApplyAll(user);
        Navigator.Go(new ShellView());
    }

    private void SignUp_Click(object sender, RoutedEventArgs e) => Navigator.Go(new SignUpView());
    private void Back_Click(object sender, RoutedEventArgs e) => Navigator.Go(new WelcomeView());
}
