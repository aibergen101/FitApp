using System.Windows.Controls;
using FitApp.Services;

namespace FitApp.Controls;

public partial class BirthDateInput : UserControl
{
    private const int MinAge = 10;
    private const int MaxAge = 100;

    private bool _updating;

    public event EventHandler? SelectedDateChanged;

    public BirthDateInput()
    {
        InitializeComponent();
        _updating = true;
        MonthBox.ItemsSource = Enumerable.Range(1, 12).Select(Loc.MonthName).ToList();
        YearBox.ItemsSource = Enumerable.Range(DateTime.Today.Year - MaxAge, MaxAge - MinAge + 1).Reverse().ToList();
        FillDays();
        _updating = false;
    }

    public DateTime? SelectedDate
    {
        get => DayBox.SelectedItem is int day && MonthBox.SelectedIndex >= 0 && YearBox.SelectedItem is int year
            ? new DateTime(year, MonthBox.SelectedIndex + 1, day)
            : null;
        set
        {
            _updating = true;
            MonthBox.SelectedIndex = value?.Month - 1 ?? -1;
            YearBox.SelectedItem = value?.Year;
            FillDays();
            DayBox.SelectedItem = value?.Day;
            _updating = false;
            SelectedDateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void FillDays()
    {
        int month = MonthBox.SelectedIndex + 1;
        int count = month == 0 ? 31 : DateTime.DaysInMonth(YearBox.SelectedItem as int? ?? 2000, month);
        if (DayBox.Items.Count == count) return;
        int? day = DayBox.SelectedItem as int?;
        DayBox.ItemsSource = Enumerable.Range(1, count).ToList();
        DayBox.SelectedItem = day == null ? null : Math.Min(day.Value, count);
    }

    private void Box_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_updating) return;
        _updating = true;
        FillDays();
        _updating = false;
        SelectedDateChanged?.Invoke(this, EventArgs.Empty);
    }
}
