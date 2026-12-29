using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FitApp.Services;

public static class Ui
{
    public static T? Checked<T>(Panel panel) where T : struct, Enum
    {
        foreach (var rb in panel.Children.OfType<RadioButton>())
            if (rb.IsChecked == true && Enum.TryParse<T>(rb.Tag?.ToString(), out var v)) return v;
        return null;
    }

    public static string? CheckedTag(Panel panel)
        => panel.Children.OfType<RadioButton>().FirstOrDefault(r => r.IsChecked == true)?.Tag?.ToString();

    public static void Check(Panel panel, object value)
    {
        foreach (var rb in panel.Children.OfType<RadioButton>())
            rb.IsChecked = rb.Tag?.ToString() == value.ToString();
    }

    public static void FillChips<T>(Panel panel, string group, T selected, Action<T>? changed = null) where T : struct, Enum
    {
        panel.Children.Clear();
        foreach (var v in Enum.GetValues<T>())
        {
            var rb = new RadioButton
            {
                Style = (Style)Application.Current.Resources["Chip"],
                GroupName = group,
                Tag = v.ToString(),
                Content = Loc.Enum(v),
                IsChecked = v.Equals(selected),
            };
            if (changed != null) rb.Checked += (_, _) => changed(v);
            panel.Children.Add(rb);
        }
    }

    public static bool Confirm(string message, string title = "FitApp")
    {
        var no = new Button { Content = Loc.T("Common_No"), IsDefault = true, IsCancel = true, MinWidth = 100 };
        var yes = new Button { Content = Loc.T("Common_Yes"), MinWidth = 100, Margin = new Thickness(0, 0, 8, 0),
            Style = (Style)Application.Current.Resources["SecondaryButton"] };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(yes);
        buttons.Children.Add(no);
        var panel = new StackPanel { Margin = new Thickness(24), Width = 380 };
        panel.Children.Add(new TextBlock { Text = message, FontSize = 15, Margin = new Thickness(0, 0, 0, 22) });
        panel.Children.Add(buttons);

        var win = Dialog(panel, title);
        yes.Click += (_, _) => { win.DialogResult = true; };
        no.Click += (_, _) => { win.DialogResult = false; };
        win.Loaded += (_, _) => no.Focus();
        return win.ShowDialog() == true;
    }

    public static void Info(string message)
        => MessageBox.Show(Application.Current.MainWindow, message, "FitApp", MessageBoxButton.OK, MessageBoxImage.Information);

    public static string? Prompt(string title, string initial = "")
    {
        var box = new TextBox { Text = initial, Margin = new Thickness(0, 10, 0, 16), MinWidth = 320 };
        var ok = new Button { Content = Loc.T("Common_Ok"), IsDefault = true, MinWidth = 90 };
        var cancel = new Button { Content = Loc.T("Common_Cancel"), IsCancel = true, MinWidth = 90, Margin = new Thickness(8, 0, 0, 0),
            Style = (Style)Application.Current.Resources["SecondaryButton"] };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock { Text = title, Style = (Style)Application.Current.Resources["H3"] });
        panel.Children.Add(box);
        panel.Children.Add(buttons);

        var win = Dialog(panel, title);
        ok.Click += (_, _) => { win.DialogResult = true; };
        win.Loaded += (_, _) => { box.Focus(); box.SelectAll(); };
        return win.ShowDialog() == true ? box.Text.Trim() : null;
    }

    public static Window Dialog(UIElement content, string title, double width = double.NaN, double height = double.NaN)
    {
        var win = new Window
        {
            Title = title,
            Content = content,
            Owner = Application.Current.MainWindow,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ResizeMode = ResizeMode.NoResize,
            Background = (Brush)Application.Current.Resources["SurfaceBrush"],
            Foreground = (Brush)Application.Current.Resources["TextBrush"],
            FlowDirection = Loc.Flow,
            FontFamily = new FontFamily("Segoe UI"),
            ShowInTaskbar = false,
        };
        if (double.IsNaN(width) || double.IsNaN(height)) win.SizeToContent = SizeToContent.WidthAndHeight;
        if (!double.IsNaN(width)) win.Width = width;
        if (!double.IsNaN(height)) win.Height = height;
        return win;
    }
}
