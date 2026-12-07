using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FitApp.Controls;

/// <summary>A muted video that plays in a loop (intro background and exercise technique clips).</summary>
public partial class LoopingVideo : UserControl
{
    public static readonly DependencyProperty SourcePathProperty = DependencyProperty.Register(
        nameof(SourcePath), typeof(string), typeof(LoopingVideo), new PropertyMetadata(null, (d, _) => ((LoopingVideo)d).Load()));

    public static readonly DependencyProperty StretchProperty = DependencyProperty.Register(
        nameof(Stretch), typeof(Stretch), typeof(LoopingVideo), new PropertyMetadata(Stretch.Uniform, (d, e) => ((LoopingVideo)d).Player.Stretch = (Stretch)e.NewValue));

    public string? SourcePath
    {
        get => (string?)GetValue(SourcePathProperty);
        set => SetValue(SourcePathProperty, value);
    }

    public Stretch Stretch
    {
        get => (Stretch)GetValue(StretchProperty);
        set => SetValue(StretchProperty, value);
    }

    public LoopingVideo()
    {
        InitializeComponent();
        Loaded += (_, _) => Load();
        Unloaded += (_, _) => Player.Stop();
    }

    private void Load()
    {
        if (!IsLoaded) return;
        if (string.IsNullOrEmpty(SourcePath) || !System.IO.File.Exists(SourcePath))
        {
            Player.Stop();
            Player.Source = null;
            Placeholder.Visibility = Visibility.Visible;
            return;
        }
        Player.Source = new Uri(SourcePath, UriKind.Absolute);
        Player.Play();
    }

    private void Player_MediaOpened(object sender, RoutedEventArgs e) => Placeholder.Visibility = Visibility.Collapsed;

    private void Player_MediaEnded(object sender, RoutedEventArgs e)
    {
        Player.Position = TimeSpan.Zero;
        Player.Play();
    }
}
