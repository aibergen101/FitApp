using System.Windows;
using System.Windows.Controls;
using FitApp.Data;
using FitApp.Models;
using FitApp.Services;

namespace FitApp.Views;

/// <summary>Create a custom food with calories, macros and fiber per 100 g.</summary>
public partial class CustomFoodWindow : Window
{
    private readonly Dictionary<string, TextBox> _boxes = new();

    private static readonly (string key, string label, bool required)[] FieldDefs =
    [
        ("Kcal", "Macro_Calories", true), ("Protein", "Macro_Protein", true), ("Carbs", "Macro_Carbs", true), ("Fat", "Macro_Fat", true),
        ("Fiber", "Macro_Fiber", false),
    ];

    private static readonly Dictionary<string, string> UnitOf = new()
    {
        ["Kcal"] = "kcal", ["Protein"] = "g", ["Carbs"] = "g", ["Fat"] = "g", ["Fiber"] = "g",
    };

    public Food? Created { get; private set; }

    public CustomFoodWindow()
    {
        InitializeComponent();
        FlowDirection = Loc.Flow;
        foreach (var (key, label, required) in FieldDefs)
        {
            var panel = new StackPanel { Margin = new Thickness(0, 0, 10, 0) };
            panel.Children.Add(new TextBlock { Text = $"{Loc.T(label)} ({UnitOf[key]}){(required ? " *" : "")}", Style = (Style)FindResource("FieldLabel") });
            var box = new TextBox { Text = required ? "" : "0" };
            panel.Children.Add(box);
            _boxes[key] = box;
            Fields.Children.Add(panel);
        }
    }

    private double V(string key) => Units.TryParse(_boxes[key].Text, out var v) ? Math.Max(v, 0) : 0;

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameBox.Text) || FieldDefs.Where(f => f.required).Any(f => !Units.TryParse(_boxes[f.key].Text, out _)))
        {
            ErrorText.Text = Loc.T("Err_FoodFields");
            ErrorText.Visibility = Visibility.Visible;
            return;
        }
        string name = NameBox.Text.Trim();
        var food = new Food
        {
            NameEn = name, NameAr = name, NameTr = name, NameFr = name,
            IsCustom = true, UserId = Session.UserId,
            Kcal = V("Kcal"), Protein = V("Protein"), Carbs = V("Carbs"), Fat = V("Fat"), Fiber = V("Fiber"),
        };
        using var db = new AppDbContext();
        db.Foods.Add(food);
        db.SaveChanges();
        Created = food;
        DialogResult = true;
    }
}
