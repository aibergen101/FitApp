using System.Windows;
using System.Windows.Threading;
using FitApp.Data;
using FitApp.Services;

namespace FitApp;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandledException;

        // Every window (dialogs too) gets an icon and a title bar that match the theme.
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent,
            new RoutedEventHandler((s, _) => ThemeManager.StyleWindow((Window)s)));

        DbSeeder.Initialize();
        ThemeManager.Apply(AppSettings.LastTheme);
        Loc.Apply(AppSettings.LastLanguage);

        var window = new MainWindow();
        MainWindow = window;
        window.Show();
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(e.Exception.Message, "FitApp", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
