using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FitApp.Data;
using FitApp.Models;
using FitApp.Services;
using LiveChartsCore;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.Painting.Effects;
using LiveChartsCore.SkiaSharpView.WPF;
using SkiaSharp;

namespace FitApp.Views;

/// <summary>Progress charts: weight line, muscle-focus donut, workout history and calorie bars. Colors follow the theme.</summary>
public partial class ProgressView : UserControl
{
    private record LegendRow(string Name, string Value, Brush Color);

    private int _days = 7;

    public ProgressView()
    {
        InitializeComponent();
        MuscleChart.SizeChanged += (_, _) => FitDonut();
        WeightUnitText.Text = Units.WeightLabel;
        Load();
    }

    private static SKColor Sk(string key)
    {
        var c = ThemeManager.Color(key);
        return new SKColor(c.R, c.G, c.B, c.A);
    }

    private static readonly string[] Palette = ["Chart1", "Chart2", "Chart3", "Chart4", "Chart5", "Chart6"];

    private Axis XAxis(IList<string> labels) => new()
    {
        Labels = labels,
        LabelsPaint = new SolidColorPaint(Sk("Subtext")),
        TextSize = 12,
        SeparatorsPaint = null,
        LabelsRotation = labels.Count > 10 ? -45 : 0,
    };

    private Axis YAxis(string unit, double? min = null) => new()
    {
        LabelsPaint = new SolidColorPaint(Sk("Subtext")),
        SeparatorsPaint = new SolidColorPaint(Sk("ChartGrid")) { StrokeThickness = 1 },
        TextSize = 12,
        MinLimit = min,
        Labeler = v => $"{Units.Num(v)} {unit}",
    };

    private void StyleChart(CartesianChart chart)
    {
        chart.Background = ThemeManager.Brush("Surface"); // without this the chart canvas is painted white
        chart.LegendTextPaint = new SolidColorPaint(Sk("Text"));
        chart.TooltipTextPaint = new SolidColorPaint(Sk("Text"));
        chart.TooltipBackgroundPaint = new SolidColorPaint(Sk("Surface2"));
    }

    private static string DayLabel(DateTime d) => d.ToString("dd/MM");

    private void Load()
    {
        var user = Session.User!;
        var from = DateTime.Today.AddDays(-(_days - 1));
        var days = Enumerable.Range(0, _days).Select(i => from.AddDays(i)).ToList();

        using var db = new AppDbContext();

        // ---- Weight: every weigh-in in the range + dashed target line ----
        var weights = db.WeightEntries.Where(w => w.UserId == user.Id && w.Date >= from).OrderBy(w => w.Date).ToList();
        WeightEmpty.Visibility = weights.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        var wLabels = weights.Select(w => DayLabel(w.Date)).ToList();
        WeightChart.Series =
        [
            new LineSeries<double>
            {
                Name = Loc.T("Progress_Weight"),
                Values = weights.Select(w => Math.Round(Units.KgToDisplay(w.WeightKg), 1)).ToArray(),
                Stroke = new SolidColorPaint(Sk("Chart1"), 3),
                Fill = new SolidColorPaint(Sk("Chart1").WithAlpha(40)),
                GeometryStroke = new SolidColorPaint(Sk("Chart1"), 3),
                GeometryFill = new SolidColorPaint(Sk("Surface")),
                GeometrySize = 9,
                LineSmoothness = 0.3,
            },
            new LineSeries<double>
            {
                Name = Loc.T("Progress_Target"),
                Values = weights.Select(_ => Math.Round(Units.KgToDisplay(user.TargetWeightKg), 1)).ToArray(),
                Stroke = new SolidColorPaint(Sk("Chart3"), 2) { PathEffect = new DashEffect([8, 6]) },
                Fill = null,
                GeometrySize = 0,
                GeometryFill = null,
                GeometryStroke = null,
                LineSmoothness = 0,
            },
        ];
        var allWeights = weights.Select(w => Units.KgToDisplay(w.WeightKg)).Append(Units.KgToDisplay(user.TargetWeightKg)).ToList();
        WeightChart.XAxes = [XAxis(wLabels)];
        WeightChart.YAxes = [YAxis(Units.WeightLabel, allWeights.Count > 0 ? Math.Floor(allWeights.Min() - 2) : null)];
        StyleChart(WeightChart);
        CurrentWeightText.Text = $"{Loc.T("Progress_Current")}: {Units.FormatWeight(user.WeightKg)}";
        TargetWeightText.Text = $"{Loc.T("Progress_Target")}: {Units.FormatWeight(user.TargetWeightKg)}";

        // ---- Workouts in range ----
        var sessions = Repo.Sessions(db, from, DateTime.Today.AddDays(1));

        // Muscle focus: sets per muscle group
        var perGroup = Enum.GetValues<MuscleGroup>()
            .Select(g => (group: g, sets: sessions.SelectMany(s => s.Exercises).Where(e => e.Exercise?.MuscleGroup == g).Sum(e => e.Sets.Count)))
            .ToList();
        int totalSets = perGroup.Sum(p => p.sets);
        MuscleEmpty.Visibility = totalSets == 0 ? Visibility.Visible : Visibility.Collapsed;
        MuscleChart.Series = perGroup.Where(p => p.sets > 0).Select(p => (ISeries)new PieSeries<int>
        {
            Name = Loc.Enum(p.group),
            Values = [p.sets],
            Fill = new SolidColorPaint(Sk(Palette[(int)p.group % Palette.Length])),
            Stroke = new SolidColorPaint(Sk("Surface"), 2),
        }).ToArray();
        FitDonut();
        MuscleChart.Background = ThemeManager.Brush("Surface");
        MuscleChart.LegendPosition = LegendPosition.Hidden;
        MuscleChart.TooltipTextPaint = new SolidColorPaint(Sk("Text"));
        MuscleChart.TooltipBackgroundPaint = new SolidColorPaint(Sk("Surface2"));
        MuscleTable.ItemsSource = perGroup.Select(p => new LegendRow(Loc.Enum(p.group),
            totalSets == 0 ? "0" : $"{p.sets} ({Math.Round(p.sets * 100.0 / totalSets)}%)",
            ThemeManager.Brush(Palette[(int)p.group % Palette.Length]))).ToList();

        // Workout history
        int count = sessions.Count;
        int totalSec = sessions.Sum(s => s.DurationSeconds);
        CountText.Text = count.ToString();
        TotalTimeText.Text = Display.Duration(totalSec);
        AvgTimeText.Text = count == 0 ? "—" : Display.Duration(totalSec / count);
        VolumeText.Text = Units.FormatWeight(sessions.Sum(Repo.Volume));

        // ---- Calories per day as bars + dashed target ----
        var targets = NutritionCalculator.For(user);
        var meals = db.MealEntries.Where(m => m.UserId == user.Id && m.Date >= from).Select(m => new { m.Date, m.Grams, m.Food!.Kcal }).ToList();
        var perDay = days.Select(d => Math.Round(meals.Where(m => m.Date == d).Sum(m => m.Kcal * m.Grams / 100))).ToArray();
        CaloriesChart.Series =
        [
            new ColumnSeries<double>
            {
                Name = Loc.T("Macro_Calories"),
                Values = perDay,
                Fill = new SolidColorPaint(Sk("Chart2")),
                MaxBarWidth = 36,
                Rx = 4, Ry = 4,
            },
            new LineSeries<double>
            {
                Name = Loc.T("Progress_Target"),
                Values = days.Select(_ => targets.Kcal).ToArray(),
                Stroke = new SolidColorPaint(Sk("Chart3"), 2) { PathEffect = new DashEffect([8, 6]) },
                Fill = null,
                GeometrySize = 0,
                GeometryFill = null,
                GeometryStroke = null,
                LineSmoothness = 0,
            },
        ];
        CaloriesChart.XAxes = [XAxis(days.Select(DayLabel).ToList())];
        CaloriesChart.YAxes = [YAxis(Loc.T("Unit_Kcal"), 0)];
        StyleChart(CaloriesChart);
    }

    private void Range_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsInitialized || Range30 == null) return;
        _days = Range30.IsChecked == true ? 30 : 7;
        Load();
    }

    private void LogWeight_Click(object sender, RoutedEventArgs e)
    {
        if (!Units.TryParse(TodayWeightBox.Text, out double v) || Units.DisplayToKg(v) < 30 || Units.DisplayToKg(v) > 300)
        {
            Ui.Info(Loc.T("Err_Weight"));
            return;
        }
        Repo.LogWeight(Units.DisplayToKg(v));
        TodayWeightBox.Text = "";
        Load();
    }

    /// <summary>Keeps the ring equally thick at any window size.</summary>
    private void FitDonut()
    {
        double inner = 0.22 * Math.Min(MuscleChart.ActualWidth, MuscleChart.ActualHeight);
        foreach (var slice in MuscleChart.Series.OfType<PieSeries<int>>()) slice.InnerRadius = inner;
    }
}
