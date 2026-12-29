using System.Windows;
using System.Windows.Input;
using FitApp.Services;
using FitApp.Views;

namespace FitApp;

public partial class MainWindow : Window
{
    private bool _fullScreen;
    private bool _switching;

    public MainWindow()
    {
        InitializeComponent();
        FitToScreen();
        SetFullScreen(true);
        FlowDirection = Loc.Flow;
        Navigator.Host = Host;
        Navigator.Go(new WelcomeView());
    }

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

    private void SetFullScreen(bool on)
    {
        _switching = true;
        WindowState = WindowState.Normal;
        WindowStyle = on ? WindowStyle.None : WindowStyle.SingleBorderWindow;
        ResizeMode = on ? ResizeMode.CanMinimize : ResizeMode.CanResize;
        FullScreenBar.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        if (on) WindowState = WindowState.Maximized;
        _fullScreen = on;
        _switching = false;
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        if (_switching) return;
        bool wanted = WindowState == WindowState.Minimized ? _fullScreen : WindowState == WindowState.Maximized;
        if (wanted != _fullScreen) Dispatcher.BeginInvoke(() => SetFullScreen(wanted));
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Key != Key.F11 || e.IsRepeat) return;
        SetFullScreen(!_fullScreen);
        e.Handled = true;
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void ExitFullScreen_Click(object sender, RoutedEventArgs e) => SetFullScreen(false);

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
