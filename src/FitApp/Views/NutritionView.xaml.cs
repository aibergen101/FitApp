using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using FitApp.Data;
using FitApp.Models;
using FitApp.Services;

namespace FitApp.Views;

/// <summary>Meals split into breakfast, lunch, dinner and snacks, with macros, vitamins, water and a ready meal plan.</summary>
public partial class NutritionView : UserControl
{
    private record EntryRow(int Id, string Name, string Grams, string Macros);
    private record MealCard(MealType Meal, string Title, string Summary, List<EntryRow> Entries);

    private DateTime _date = DateTime.Today;
    private bool _showPlan;

    public NutritionView()
    {
        InitializeComponent();
        _showPlan = Session.User!.WantsReadyMealPlan;
        Load();
    }

    private void Load()
    {
        var user = Session.User!;
        DateText.Text = (_date == DateTime.Today ? Loc.T("Common_Today") + ", " : "") + Loc.Date(_date);
        var targets = NutritionCalculator.For(user);

        using var db = new AppDbContext();
        var entries = Repo.Meals(db, _date);

        MealsList.ItemsSource = Enum.GetValues<MealType>().Select(meal =>
        {
            var list = entries.Where(e => e.Meal == meal).ToList();
            var t = Repo.Totals(list);
            return new MealCard(meal, Loc.Enum(meal),
                Loc.F("Nutrition_MealSummary", Units.Num(t.Kcal), Units.Num(t.Protein), Units.Num(t.Carbs), Units.Num(t.Fat)),
                list.Select(e => new EntryRow(e.Id, Display.Name(e.Food!), $"· {Units.Num(e.Grams)} g",
                    $"{Units.Num(e.Food!.Kcal * e.Grams / 100)} {Loc.T("Unit_Kcal")}")).ToList());
        }).ToList();

        // Totals vs targets
        var total = Repo.Totals(entries);
        while (TotalsPanel.Children.Count > 1) TotalsPanel.Children.RemoveAt(1);
        AddBar(TotalsPanel, Loc.T("Macro_Calories"), total.Kcal, targets.Kcal, Loc.T("Unit_Kcal"), "Accent");
        AddBar(TotalsPanel, Loc.T("Macro_Protein"), total.Protein, targets.Protein, "g", "Chart1");
        AddBar(TotalsPanel, Loc.T("Macro_Carbs"), total.Carbs, targets.Carbs, "g", "Chart3");
        AddBar(TotalsPanel, Loc.T("Macro_Fat"), total.Fat, targets.Fat, "g", "Chart4");
        AddBar(TotalsPanel, Loc.T("Macro_Fiber"), total.Fiber, NutritionCalculator.FiberTarget(targets.Kcal), "g", "Chart2");

        // Vitamins & minerals vs daily reference intake
        while (VitaminsPanel.Children.Count > 1) VitaminsPanel.Children.RemoveAt(1);
        AddBar(VitaminsPanel, Loc.T("Vit_A"), total.VitaminA, NutritionCalculator.VitaminATarget(user.Sex), "µg", "Chart5");
        AddBar(VitaminsPanel, Loc.T("Vit_C"), total.VitaminC, NutritionCalculator.VitaminCTarget(user.Sex), "mg", "Chart3");
        AddBar(VitaminsPanel, Loc.T("Vit_D"), total.VitaminD, NutritionCalculator.VitaminDTarget(user.Sex), "µg", "Chart6");
        AddBar(VitaminsPanel, Loc.T("Min_Calcium"), total.Calcium, NutritionCalculator.CalciumTarget(user.Sex), "mg", "Chart1");
        AddBar(VitaminsPanel, Loc.T("Min_Iron"), total.Iron, NutritionCalculator.IronTarget(user.Sex), "mg", "Chart4");
        AddBar(VitaminsPanel, Loc.T("Min_Potassium"), total.Potassium, NutritionCalculator.PotassiumTarget(user.Sex), "mg", "Chart2");

        // Water: goal based on body weight
        int water = db.WaterEntries.Where(w => w.UserId == user.Id && w.Date == _date).Sum(w => (int?)w.Ml) ?? 0;
        WaterText.Text = $"{water} / {targets.WaterMl} {Loc.T("Unit_Ml")}";
        WaterGoalText.Text = Loc.F("Nutrition_WaterGoalHint", Units.FormatWeight(user.WeightKg));
        Glasses.Children.Clear();
        int glasses = (int)Math.Ceiling(targets.WaterMl / 250.0);
        int filled = water / 250;
        for (int i = 0; i < glasses; i++)
            Glasses.Children.Add(new Rectangle
            {
                Width = 16, Height = 24, RadiusX = 3, RadiusY = 3, Margin = new Thickness(0, 0, 4, 4),
                Fill = i < filled ? ThemeManager.Brush("Chart6") : ThemeManager.Brush("Surface2"),
                Stroke = ThemeManager.Brush("Border"),
            });

        BuildPlan(targets.Kcal);
    }

    private void AddBar(Panel panel, string label, double value, double target, string unit, string color)
    {
        var row = new StackPanel { Margin = new Thickness(0, 6, 0, 2) };
        var header = new DockPanel();
        var amount = new TextBlock { Text = $"{Units.Num(value, value < 10 ? 1 : 0)} / {Units.Num(target)} {unit}", Style = (Style)FindResource("Sub") };
        DockPanel.SetDock(amount, Dock.Right);
        header.Children.Add(amount);
        header.Children.Add(new TextBlock { Text = label });
        row.Children.Add(header);
        row.Children.Add(new ProgressBar { Maximum = Math.Max(target, 0.01), Value = Math.Min(value, target), Foreground = ThemeManager.Brush(color), Margin = new Thickness(0, 4, 0, 0) });
        panel.Children.Add(row);
    }

    private void BuildPlan(double kcal)
    {
        PlanPanel.Children.Clear();
        ShowPlanButton.Visibility = _showPlan ? Visibility.Collapsed : Visibility.Visible;
        PlanHint.Text = Loc.F("Nutrition_PlanHint", Units.Num(kcal));
        if (!_showPlan) return;

        foreach (var group in MealPlanGenerator.Build(kcal).GroupBy(i => i.Meal))
        {
            var header = new DockPanel { Margin = new Thickness(0, 8, 0, 2) };
            var add = new Button { Content = Loc.T("Nutrition_AddMeal"), Style = (Style)FindResource("GhostButton"), Foreground = ThemeManager.Brush("Accent") };
            var items = group.ToList();
            add.Click += (_, _) => AddPlanMeal(items);
            DockPanel.SetDock(add, Dock.Right);
            header.Children.Add(add);
            header.Children.Add(new TextBlock { Text = Loc.Enum(group.Key), FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
            PlanPanel.Children.Add(header);
            foreach (var i in items)
                PlanPanel.Children.Add(new TextBlock
                {
                    Text = $"• {Display.Name(i.Food)} — {Units.Num(i.Grams)} g ({Units.Num(i.Food.Kcal * i.Grams / 100)} {Loc.T("Unit_Kcal")})",
                    Style = (Style)FindResource("Sub"),
                });
        }
    }

    private void AddPlanMeal(List<MealPlanItem> items)
    {
        using var db = new AppDbContext();
        foreach (var i in items)
            db.MealEntries.Add(new MealEntry { UserId = Session.UserId, Date = _date, Meal = i.Meal, FoodId = i.Food.Id, Grams = i.Grams });
        db.SaveChanges();
        Load();
    }

    private void ShowPlan_Click(object sender, RoutedEventArgs e) { _showPlan = true; Load(); }

    private void AddFood_Click(object sender, RoutedEventArgs e)
    {
        var meal = (MealType)((Button)sender).Tag;
        var dlg = new AddFoodWindow(meal);
        if (dlg.ShowDialog() != true || dlg.Food == null) return;
        using var db = new AppDbContext();
        db.MealEntries.Add(new MealEntry { UserId = Session.UserId, Date = _date, Meal = dlg.Meal, FoodId = dlg.Food.Id, Grams = dlg.Grams });
        db.SaveChanges();
        Load();
    }

    private void DeleteEntry_Click(object sender, RoutedEventArgs e)
    {
        using var db = new AppDbContext();
        var entry = db.MealEntries.Find((int)((Button)sender).Tag);
        if (entry != null) { db.MealEntries.Remove(entry); db.SaveChanges(); }
        Load();
    }

    private void Water_Click(object sender, RoutedEventArgs e)
    {
        using var db = new AppDbContext();
        db.WaterEntries.Add(new WaterEntry { UserId = Session.UserId, Date = _date, Ml = int.Parse((string)((Button)sender).Tag) });
        db.SaveChanges();
        Load();
    }

    private void UndoWater_Click(object sender, RoutedEventArgs e)
    {
        using var db = new AppDbContext();
        var last = db.WaterEntries.Where(w => w.UserId == Session.UserId && w.Date == _date).OrderByDescending(w => w.Id).FirstOrDefault();
        if (last != null) { db.WaterEntries.Remove(last); db.SaveChanges(); }
        Load();
    }

    private void Prev_Click(object sender, RoutedEventArgs e) { _date = _date.AddDays(-1); Load(); }
    private void Next_Click(object sender, RoutedEventArgs e) { _date = _date.AddDays(1); Load(); }
    private void Today_Click(object sender, RoutedEventArgs e) { _date = DateTime.Today; Load(); }
}
