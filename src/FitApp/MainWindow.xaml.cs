using System.Windows;
using System.Windows.Input;
using FitApp.Services;
using FitApp.Views;

namespace FitApp;

/// <summary>
/// The app window. It is either full screen (covers the taskbar, with its own minimize / window / close buttons)
/// or a normal window; maximizing the normal window, or F11, goes back to full screen.
/// </summary>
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

    /// <summary>
    /// The app starts full screen; this is the size it gets when the user leaves full screen.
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

    private void SetFullScreen(bool on)
    {
        _switching = true;
        // Back to normal first: Windows only recalculates the maximized size (with or without the taskbar) on maximizing.
        WindowState = WindowState.Normal;
        WindowStyle = on ? WindowStyle.None : WindowStyle.SingleBorderWindow;
        // CanMinimize: without a maximize box the window covers the taskbar, and a click on the taskbar icon still minimizes it.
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
        // The maximize button (or a Windows shortcut) means full screen. Deferred, because Windows is still resizing the window here.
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
