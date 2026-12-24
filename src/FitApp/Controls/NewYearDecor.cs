using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using FitApp.Models;
using FitApp.Services;

namespace FitApp.Controls;

public enum DecorKind { Snow, Garland, Tree }

/// <summary>
/// Quiet decoration of the New Year theme; empty in every other theme. Never takes clicks.
/// Stands still when animations are turned off in Windows.
/// </summary>
public class NewYearDecor : Canvas
{
    private static readonly Color[] Bulbs = [Rgb(0xD9B25F), Rgb(0xC9524F), Rgb(0x4FA37A), Rgb(0x7FB4CF)];

    /// <summary>The tree is left out below this height, where it would run into the navigation items.</summary>
    private const double MinTreeSpace = 610;

    public DecorKind Kind { get; set; }

    public NewYearDecor()
    {
        IsHitTestVisible = false;
        ClipToBounds = true;
        Loaded += (_, _) => { ThemeManager.ThemeChanged += Rebuild; Rebuild(); };
        Unloaded += (_, _) => { ThemeManager.ThemeChanged -= Rebuild; Children.Clear(); };
        SizeChanged += (_, _) => Rebuild();
    }

    private void Rebuild()
    {
        Children.Clear();
        if (!IsLoaded || ThemeManager.Current != AppTheme.NewYear || ActualWidth < 1 || ActualHeight < 1) return;
        var random = new Random(2027); // the same picture every time the window is resized
        switch (Kind)
        {
            case DecorKind.Snow: AddSnow(random); break;
            case DecorKind.Garland: AddGarland(); break;
            case DecorKind.Tree: AddTree(); break;
        }
    }

    private void AddSnow(Random random)
    {
        int count = (int)Math.Clamp(ActualWidth * ActualHeight / 12000, 30, 140);
        for (int i = 0; i < count; i++)
        {
            double size = 2 + random.NextDouble() * 3.5;
            double x = random.NextDouble() * ActualWidth, start = random.NextDouble();
            var move = new TranslateTransform(x, start * ActualHeight);
            Children.Add(new Ellipse
            {
                Width = size, Height = size, Fill = Brushes.White, Opacity = 0.2 + random.NextDouble() * 0.35, RenderTransform = move,
            });
            if (!SystemParameters.ClientAreaAnimation) continue;

            var fall = TimeSpan.FromSeconds(18 + random.NextDouble() * 16);
            Animate(move, TranslateTransform.YProperty, new DoubleAnimation(-size, ActualHeight + size, fall) { BeginTime = -fall * start });
            var sway = TimeSpan.FromSeconds(4 + random.NextDouble() * 4);
            Animate(move, TranslateTransform.XProperty, new DoubleAnimation(x - 10, x + 10, sway)
            {
                BeginTime = -sway * random.NextDouble(), AutoReverse = true, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
            });
        }
    }

    /// <summary>A thin wire along the top edge with small bulbs that slowly dim in turn.</summary>
    private void AddGarland()
    {
        const double sag = 10;
        int loops = Math.Max(1, (int)Math.Round(ActualWidth / 170));
        double width = ActualWidth / loops;
        double WireY(double t) => 4 * sag * t * (1 - t);

        var wire = new Polyline { Stroke = new SolidColorBrush(Rgb(0x3A5449)), StrokeThickness = 1.2 };
        for (int i = 0; i <= loops * 20; i++) wire.Points.Add(new Point(i * width / 20, WireY(i % 20 / 20.0)));
        Children.Add(wire);

        for (int i = 0; i < loops * 5; i++)
        {
            double t = (i % 5 + 0.5) / 5;
            AddBulb((i / 5 + t) * width, WireY(t) + 3, 6, i);
        }
    }

    /// <summary>A small flat fir tree at the bottom, centered.</summary>
    private void AddTree()
    {
        if (ActualHeight < MinTreeSpace) return;
        double x = ActualWidth / 2, y = ActualHeight - 118;
        AddShape(Rgb(0x4A3A2A), $"M {F(x - 5)},{F(y + 98)} h 10 v 14 h -10 Z");
        AddShape(Rgb(0x1C3B2F), $"M {F(x)},{F(y + 48)} l 42,52 h -84 Z");
        AddShape(Rgb(0x234838), $"M {F(x)},{F(y + 28)} l 33,44 h -66 Z");
        AddShape(Rgb(0x2B5643), $"M {F(x)},{F(y + 10)} l 24,34 h -48 Z");
        AddShape(Rgb(0xD9B25F), $"M {F(x)},{F(y)} l 2.6,6 6.4,0.6 -4.8,4.3 1.4,6.3 -5.6,-3.3 -5.6,3.3 1.4,-6.3 -4.8,-4.3 6.4,-0.6 Z");

        (double X, double Y)[] bulbs = [(-6, 34), (8, 38), (-14, 62), (3, 56), (17, 64), (-25, 91), (-7, 84), (11, 90), (27, 93)];
        for (int i = 0; i < bulbs.Length; i++) AddBulb(x + bulbs[i].X, y + bulbs[i].Y, 5, i);
    }

    private void AddShape(Color color, string path)
        => Children.Add(new System.Windows.Shapes.Path { Fill = new SolidColorBrush(color), Data = Geometry.Parse(path) });

    private void AddBulb(double x, double y, double size, int index)
    {
        var bulb = new Ellipse { Width = size, Height = size, Fill = new SolidColorBrush(Bulbs[index % Bulbs.Length]), Opacity = 0.9 };
        SetLeft(bulb, x - size / 2);
        SetTop(bulb, y - size / 2);
        Children.Add(bulb);
        if (SystemParameters.ClientAreaAnimation)
            Animate(bulb, OpacityProperty, new DoubleAnimation(0.9, 0.4, TimeSpan.FromSeconds(3)) { BeginTime = TimeSpan.FromSeconds(-1.7 * index % 6), AutoReverse = true });
    }

    private static void Animate(IAnimatable target, DependencyProperty property, DoubleAnimation animation)
    {
        animation.RepeatBehavior = RepeatBehavior.Forever;
        Timeline.SetDesiredFrameRate(animation, 30); // slow movement; saves processor time
        target.BeginAnimation(property, animation);
    }

    private static string F(double value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static Color Rgb(int hex) => Color.FromRgb((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex);
}
