using System.Windows;
using FitApp.Services;
using FitApp.Views;

namespace FitApp;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        FitToScreen();
        FlowDirection = Loc.Flow;
        Navigator.Host = Host;
        Navigator.Go(new WelcomeView());
    }

    /// <summary>
    /// The app starts maximized; this is the size it gets when the user restores the window.
    /// Keeps the whole window, title bar included, inside the visible desktop. On small or scaled screens
    /// (for example 1920x1080 at 150%) the default size is taller than the desktop, which pushed the
    /// close button off the top edge until the window was resized.
    /// </summary>
    private void FitToScreen()
    {
        var area = SystemParameters.WorkArea;
        MinWidth = Math.Min(MinWidth, area.Width);
        MinHeight = Math.Min(MinHeight, area.Height);
        Width = Math.Min(Width, area.Width);
        Height = Math.Min(Height, area.Height);
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + (area.Height - Height) / 2;
    }
}
