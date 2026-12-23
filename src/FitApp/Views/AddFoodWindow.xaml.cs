using System.Windows;
using System.Windows.Controls;
using FitApp.Data;
using FitApp.Models;
using FitApp.Services;

namespace FitApp.Views;

/// <summary>Search the food database and add an amount in grams to a meal.</summary>
public partial class AddFoodWindow : Window
{
    private record Item(Food Food, string Name, string Per100);

    private List<Item> _all = new();

    public Food? Food { get; private set; }
    public double Grams { get; private set; }
    public MealType Meal { get; private set; }

    public AddFoodWindow(MealType meal)
    {
        InitializeComponent();
        FlowDirection = Loc.Flow;
        Owner = Application.Current.MainWindow;
        Meal = meal;
        Ui.FillChips(MealPanel, "meal", meal, m => Meal = m);
        LoadFoods();
        UpdatePreview();
        Loaded += (_, _) => SearchBox.Focus();
    }

    private void LoadFoods(int? select = null)
    {
        using var db = new AppDbContext();
        _all = db.Foods.Where(f => !f.IsCustom || f.UserId == Session.UserId).ToList()
            .Select(f => new Item(f, Display.Name(f) + (f.IsCustom ? " ★" : ""),
                Loc.F("Food_Per100", Units.Num(f.Kcal), Units.Num(f.Protein, 1), Units.Num(f.Carbs, 1), Units.Num(f.Fat, 1))))
            .OrderBy(i => i.Name).ToList();
        Refresh();
        if (select != null) List.SelectedItem = _all.FirstOrDefault(i => i.Food.Id == select);
    }

    private void Refresh()
    {
        string q = SearchBox.Text.Trim();
        List.ItemsSource = _all.Where(i => q == "" || i.Name.Contains(q, StringComparison.CurrentCultureIgnoreCase)
                                                    || i.Food.NameEn.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    private void UpdatePreview()
    {
        if (!IsInitialized) return; // GramsBox raises TextChanged while the XAML is still loading
        AddButton.IsEnabled = List.SelectedItem != null;
        if (List.SelectedItem is not Item item || !Units.TryParse(GramsBox.Text, out double g))
        {
            PreviewText.Text = MicrosText.Text = "";
            return;
        }
        var f = item.Food;
        double m = g / 100;
        PreviewText.Text = Loc.F("Food_Preview", Units.Num(f.Kcal * m), Units.Num(f.Protein * m, 1), Units.Num(f.Carbs * m, 1), Units.Num(f.Fat * m, 1));
        MicrosText.Text = Micros(f, m);
    }

    /// <summary>What the chosen amount contains (fiber, vitamins, minerals). Facts about the food only, no daily norm.</summary>
    private static string Micros(Food f, double m)
    {
        (string key, double value, string unit)[] all =
        [
            ("Macro_Fiber", f.Fiber, "g"), ("Vit_A", f.VitaminA, "µg"), ("Vit_C", f.VitaminC, "mg"), ("Vit_D", f.VitaminD, "µg"),
            ("Min_Calcium", f.Calcium, "mg"), ("Min_Iron", f.Iron, "mg"), ("Min_Potassium", f.Potassium, "mg"),
        ];
        return string.Join(" · ", all.Where(x => x.value * m >= 0.05)
            .Select(x => $"{Loc.T(x.key)} {Units.Num(x.value * m, x.value * m < 10 ? 1 : 0)} {x.unit}"));
    }

    private void Search_Changed(object sender, TextChangedEventArgs e) => Refresh();
    private void List_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdatePreview();
    private void Grams_Changed(object sender, TextChangedEventArgs e) => UpdatePreview();

    private void Custom_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new CustomFoodWindow { Owner = this };
        if (dlg.ShowDialog() == true && dlg.Created != null) LoadFoods(dlg.Created.Id);
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        if (List.SelectedItem is not Item item) return;
        if (!Units.TryParse(GramsBox.Text, out double g) || g <= 0 || g > 5000) { GramsBox.Focus(); return; }
        Food = item.Food;
        Grams = g;
        DialogResult = true;
    }
}
