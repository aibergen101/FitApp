using System.Windows.Controls;

namespace FitApp.Services;

public static class Navigator
{
    public static ContentControl? Host { get; set; }

    public static void Go(object view)
    {
        if (Host == null) return;
        if (Host.Content is IDisposable old) old.Dispose();
        Host.Content = view;
    }
}
