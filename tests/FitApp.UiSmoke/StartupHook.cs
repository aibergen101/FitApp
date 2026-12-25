using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using FitApp.Controls;
using FitApp.Data;
using FitApp.Models;
using FitApp.Services;
using FitApp.Views;
using Button = System.Windows.Controls.Button;
using ListBox = System.Windows.Controls.ListBox;

/// <summary>
/// Runs inside the real FitApp.exe on Windows (as a .NET startup hook), walks through every page in every
/// theme and saves screenshots. Any unhandled exception or failed check ends the run with exit code 1.
/// Uses the normal database path, so run it on a build machine, not on a PC with your own FitApp data.
/// Usage: set DOTNET_STARTUP_HOOKS to FitApp.UiSmoke.dll and FITAPP_SMOKE_OUT to a folder, then start FitApp.exe.
/// </summary>
internal static class StartupHook
{
    private static readonly List<string> Failures = new();
    private static string _out = "";

    /// <summary>Called by .NET before the app's own Main.</summary>
    public static void Initialize()
    {
        _out = Environment.GetEnvironmentVariable("FITAPP_SMOKE_OUT") ?? Path.GetFullPath("screenshots");
        Directory.CreateDirectory(_out);
        new Thread(Attach) { IsBackground = true }.Start();
    }

    // Separate method, so WPF is loaded only after the app itself has started.
    private static void Attach()
    {
        while (Application.Current == null) Thread.Sleep(50);
        var dispatcher = Application.Current.Dispatcher;
        dispatcher.UnhandledExceptionFilter += (_, e) => { Failures.Add(e.Exception.ToString()); Finish(); };
        dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, async () =>
        {
            try
            {
                using (var db = new AppDbContext())
                    if (db.Users.Any()) throw new InvalidOperationException("This PC has FitApp accounts; refusing to touch them.");
                await Run();
            }
            catch (Exception ex) { Failures.Add(ex.ToString()); }
            Finish();
        });
    }

    private static void Finish()
    {
        File.WriteAllLines(Path.Combine(_out, "result.txt"), Failures.Count == 0 ? ["All checks passed."] : Failures.Select(f => "FAIL: " + f));
        Environment.Exit(Failures.Count == 0 ? 0 : 1);
    }

    private static async Task Run()
    {
        var main = Application.Current.MainWindow!;
        await Task.Delay(3000);

        await CheckWindow(main);
        Check(ThemeManager.Current == AppTheme.Performance, "Performance is not the default theme");
        CheckVideoPlays(Navigator.Host!.Content, "welcome");
        Shot("01-welcome");

        // Sign up through the real form
        Navigator.Go(new SignUpView());
        var signUp = (SignUpView)Navigator.Host!.Content;
        await Task.Delay(300);
        Named<System.Windows.Controls.TextBox>(signUp, "NameBox").Text = "Alex Morgan";
        Named<System.Windows.Controls.TextBox>(signUp, "UsernameBox").Text = "alex";
        Named<PasswordBox>(signUp, "PasswordBox").Password = "test-password";
        Named<PasswordBox>(signUp, "ConfirmBox").Password = "test-password";
        await Task.Delay(300);
        Shot("02-signup-1");
        Click(signUp, "NextButton");
        var birth = Named<BirthDateInput>(signUp, "BirthPicker");
        Check(birth.SelectedDate == null, "Date of birth should start empty");
        Named<System.Windows.Controls.TextBox>(signUp, "HeightBox").Text = "180";
        Named<System.Windows.Controls.TextBox>(signUp, "WeightBox").Text = "78";
        await Task.Delay(300);
        Shot("03-signup-2-empty");
        Click(signUp, "NextButton");
        Check(Named<TextBlock>(signUp, "ErrorText").Visibility == Visibility.Visible, "An empty date of birth was accepted");
        CheckBirthDate(birth);
        birth.SelectedDate = new DateTime(1998, 4, 17);
        var year = Named<System.Windows.Controls.ComboBox>(birth, "YearBox");
        year.IsDropDownOpen = true;
        await Task.Delay(600);
        Shot("04-signup-2-year-list");
        year.IsDropDownOpen = false;
        for (int step = 3; step <= 5; step++)
        {
            Click(signUp, "NextButton");
            await Task.Delay(300);
            Shot($"05-signup-{step}");
        }
        Click(signUp, "NextButton");
        await Task.Delay(500);
        Check(Navigator.Host.Content is ShellView, "Sign up did not open the app");
        Check(Session.User?.BirthDate == new DateTime(1998, 4, 17), "Wrong date of birth saved");

        SeedHistory();
        var shell = (ShellView)Navigator.Host.Content;

        // Add food: pick a food in the dialog, then press Add
        shell.Go("Nutrition");
        await Task.Delay(300);
        var nutrition = Descendants<NutritionView>(shell).First();
        await WithDialog<AddFoodWindow>(() => Descendants<Button>(nutrition).First(b => b.Tag is MealType)
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent)), async dlg =>
        {
            var list = Named<ListBox>(dlg, "List");
            Check(list.Items.Count >= 50, $"Food list has only {list.Items.Count} items");
            list.SelectedIndex = 3;
            await Task.Delay(300);
            Shot("06-add-food");
            Click(dlg, "AddButton");
        });
        using (var db = new AppDbContext())
            Check(db.MealEntries.Count(m => m.UserId == Session.UserId && m.Date == DateTime.Today) == 1, "The food was not saved");

        string[] pages = ["Home", "Exercises", "Calendar", "Nutrition", "Calculator", "Progress", "Profile", "Settings"];
        foreach (var theme in new[] { AppTheme.Performance, AppTheme.Dark, AppTheme.Light, AppTheme.NewYear })
        {
            ThemeManager.Apply(theme);
            CheckIcon(main, theme);
            await Task.Delay(100);
            CheckDecor(shell, theme);
            foreach (var page in pages)
            {
                shell.Go(page);
                await Task.Delay(page is "Progress" or "Exercises" ? 2500 : 400);
                Shot($"10-{theme}-{page}");
                if (page == "Progress") CheckChartBackground(shell, theme);
                if (page == "Exercises") CheckVideoPlays(shell, "exercise");
                if (page == "Home")
                    Check(Descendants<TextBlock>(Descendants<System.Windows.Controls.ComboBox>(shell).First()).All(t => !t.Text.Contains("FitApp.")),
                        "The saved workout list shows a class name");
            }
        }

        ThemeManager.Apply(AppTheme.Performance);
        await CheckProfile(shell);
        foreach (var lang in Enum.GetValues<AppLanguage>())
        {
            Loc.Apply(lang);
            foreach (var page in pages) { shell.Go(page); await Task.Delay(150); }
            shell.Go("Progress");
            await Task.Delay(1500);
            Shot($"20-{lang}-Progress");
        }
        Loc.Apply(AppLanguage.English);

        // Every built-in exercise has a video file
        shell.Go("Exercises");
        using (var db = new AppDbContext())
            foreach (var ex in db.Exercises.Where(e => !e.IsCustom).ToList())
                Check(Display.VideoPath(ex) != null, $"No video for {ex.Key}");

        CheckOldExercises();

        // Log out: "No" stays, "Yes" leaves
        await AnswerLogout(shell, "Common_No");
        Check(Session.User != null && Navigator.Host.Content is ShellView, "\"No\" logged out anyway");
        await AnswerLogout(shell, "Common_Yes");
        Check(Session.User == null && Navigator.Host.Content is WelcomeView, "\"Yes\" did not log out");
        foreach (var lang in Enum.GetValues<AppLanguage>())
        {
            Loc.Apply(lang);
            await Task.Delay(400);
            Shot($"30-welcome-{lang}");
        }
        Loc.Apply(AppLanguage.English);
        ThemeManager.Apply(AppTheme.NewYear);
        await Task.Delay(400);
        CheckDecor((DependencyObject)Navigator.Host.Content, AppTheme.NewYear);
        Shot("31-welcome-NewYear");
    }

    /// <summary>Starts full screen over the taskbar with its own buttons; leaves and re-enters full screen without losing the title bar.</summary>
    private static async Task CheckWindow(Window main)
    {
        CheckFullScreen(main, "at the start");

        Click(main, "ExitFullScreenButton");
        await Task.Delay(500);
        var area = SystemParameters.WorkArea;
        Check(main.WindowState == WindowState.Normal && main.WindowStyle == WindowStyle.SingleBorderWindow, "The window button did not leave full screen");
        Check(!Named<Button>(main, "CloseButton").IsVisible, "The full screen buttons stay in the normal window");
        Check(main.Top >= area.Top - 1 && main.Left >= area.Left - 1 && main.Left + main.ActualWidth <= area.Right + 1
              && main.Top + main.ActualHeight <= area.Bottom + 1, "The normal window does not fit on the screen");
        Shot("00-window");

        main.WindowState = WindowState.Maximized; // what the maximize button of the title bar does
        await Task.Delay(800);
        CheckFullScreen(main, "after maximizing");

        Invoke(main, "Minimize_Click");
        await Task.Delay(500);
        Check(main.WindowState == WindowState.Minimized, "The minimize button did not minimize");
        main.WindowState = WindowState.Maximized; // what a click on the taskbar icon does
        await Task.Delay(800);
        CheckFullScreen(main, "after minimizing");

        foreach (bool full in new[] { false, true })
        {
            main.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(main)!, 0, Key.F11) { RoutedEvent = Keyboard.PreviewKeyDownEvent });
            await Task.Delay(500);
            Check(main.WindowStyle == WindowStyle.None == full, $"F11 did not switch full screen to {full}");
        }
        CheckFullScreen(main, "after F11");
    }

    /// <summary>The app is the topmost window in every corner of the screen, also where the taskbar is, and the close button is on screen.</summary>
    private static void CheckFullScreen(Window main, string when)
    {
        main.Activate();
        var dpi = VisualTreeHelper.GetDpi(main);
        int right = (int)(SystemParameters.PrimaryScreenWidth * dpi.DpiScaleX) - 2, bottom = (int)(SystemParameters.PrimaryScreenHeight * dpi.DpiScaleY) - 2;
        var handle = new System.Windows.Interop.WindowInteropHelper(main).Handle;
        foreach (var (x, y) in new[] { (1, 1), (right, 1), (1, bottom), (right / 2, bottom), (right, bottom) })
            Check(WindowFromPoint(new ScreenPoint { X = x, Y = y }) == handle, $"FitApp does not cover the screen at {x},{y} {when}");
        var close = Named<Button>(main, "CloseButton");
        Check(close.IsVisible, $"No close button {when}");
        if (!close.IsVisible) return;
        var corner = close.PointToScreen(new System.Windows.Point(close.ActualWidth, 0));
        Check(Math.Abs(corner.X - right - 2) <= 1 && Math.Abs(corner.Y) <= 1, $"The close button is not in the top right corner {when}: {corner}");
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ScreenPoint { public int X, Y; }

    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(ScreenPoint point);

    /// <summary>A database from an earlier version: saved workouts get the new exercise, finished workouts keep the old one.</summary>
    private static void CheckOldExercises()
    {
        int templateId, sessionId;
        using (var db = new AppDbContext())
        {
            var trained = new Exercise { Key = "barbell_row", MuscleGroup = MuscleGroup.Back };
            trained.Texts.Add(new ExerciseText { Lang = "en", Name = "Barbell Row" });
            var unused = new Exercise { Key = "front_raise", MuscleGroup = MuscleGroup.Shoulders };
            var template = new WorkoutTemplate
            {
                UserId = Session.UserId, Name = "Old workout",
                Exercises = [new TemplateExercise { Exercise = trained, Order = 0 }, new TemplateExercise { Exercise = unused, Order = 1 }],
            };
            var session = new WorkoutSession
            {
                UserId = Session.UserId, Name = "Old session", StartedAt = DateTime.Today.AddDays(-40),
                Exercises = [new SessionExercise { Exercise = trained, Sets = [new SetEntry { SetNumber = 1, Reps = 8, WeightKg = 50 }] }],
            };
            db.WorkoutTemplates.Add(template);
            db.WorkoutSessions.Add(session);
            db.SaveChanges();
            (templateId, sessionId) = (template.Id, session.Id);
        }
        DbSeeder.Initialize();
        using (var db = new AppDbContext())
        {
            var keys = db.TemplateExercises.Where(t => t.WorkoutTemplateId == templateId).OrderBy(t => t.Order).Select(t => t.Exercise!.Key).ToList();
            Check(keys.SequenceEqual(["seated_row", "dumbbell_shoulder_press"]), $"Old saved workout became: {string.Join(", ", keys)}");
            Check(db.SessionExercises.Any(s => s.WorkoutSessionId == sessionId && s.Exercise!.Key == "barbell_row"), "The old workout history was changed");
            Check(!db.Exercises.Any(e => e.Key == "front_raise"), "An unused old exercise stayed");
            Check(Repo.Exercises(db).Count(e => !e.IsCustom) == 24, "The exercise list does not have 24 built-in exercises");
        }
    }

    /// <summary>
    /// "More details" opens a small window and leaves the page as it is: Cancel changes nothing, Save stores the answers
    /// and updates the daily targets. The password form opens and closes in place. Saving the page keeps the other answers.
    /// </summary>
    private static async Task CheckProfile(ShellView shell)
    {
        shell.Go("Profile");
        await Task.Delay(300);
        var profile = Descendants<ProfileView>(shell).First();

        var password = Named<StackPanel>(profile, "PasswordPanel");
        Check(!password.IsVisible, "The password form does not start hidden");
        Click(profile, "PasswordToggle");
        await Task.Delay(300);
        Check(password.IsVisible, "The password form did not open");
        Click(profile, "PasswordToggle");
        await Task.Delay(300);
        Check(!password.IsVisible, "The password form did not close again");

        string before = HiddenAnswers(), targets = Named<TextBlock>(profile, "TargetsText").Text;
        double height = profile.ActualHeight, card = Named<Button>(profile, "MoreButton").TranslatePoint(default, profile).Y;
        var name = Named<System.Windows.Controls.TextBox>(profile, "NameBox");
        string oldName = name.Text;
        name.Text = "Not saved yet";
        foreach (bool save in new[] { false, true })
        {
            await WithDialog<ProfileDetailsWindow>(() => Click(profile, "MoreButton"), async dlg =>
            {
                Check(profile.ActualHeight == height && Named<Button>(profile, "MoreButton").TranslatePoint(default, profile).Y == card, "The profile page moved");
                Check(dlg.ActualWidth < 600 && dlg.ActualHeight <= SystemParameters.WorkArea.Height, $"The details window is {dlg.ActualWidth}x{dlg.ActualHeight}");
                CheckOnTop(dlg, save ? "second time" : "first time");
                if (!save) Shot("15-profile-details");
                Ui.Check(Named<WrapPanel>(dlg, "ActivityPanel"), Session.User!.ActivityLevel == ActivityLevel.Sedentary ? ActivityLevel.Active : ActivityLevel.Sedentary);
                Ui.Check(Named<WrapPanel>(dlg, "DaysPanel"), Session.User!.TrainingDaysPerWeek == 5 ? 4 : 5);
                await Task.Delay(100);
                if (save) Click(dlg, "SaveButton");
                else dlg.Close();
            });
            Check(before == HiddenAnswers() != save, save ? "The details window did not save" : "Cancel changed the details");
            Check(targets == Named<TextBlock>(profile, "TargetsText").Text != save, save ? "The daily targets did not follow the details" : "Cancel changed the daily targets");
        }
        Check(name.Text == "Not saved yet", "The details window dropped what was typed on the page");
        name.Text = oldName;

        before = HiddenAnswers();
        var closed = Task.Run(CloseMessageBox);
        Invoke(profile, "Save_Click");
        Check(await closed, "Saving the profile did not confirm");
        Check(before == HiddenAnswers(), "Saving the profile changed a hidden answer");

        foreach (var theme in new[] { AppTheme.Dark, AppTheme.Light, AppTheme.NewYear })
        {
            ThemeManager.Apply(theme);
            await WithDialog<ProfileDetailsWindow>(() => Click(profile, "MoreButton"), async dlg =>
            {
                CheckOnTop(dlg, $"{theme}, just opened");
                await Task.Delay(1000);
                CheckOnTop(dlg, $"{theme}, after a second");
                Shot($"15-profile-details-{theme}");
                CheckOnTop(dlg, $"{theme}, after the screenshot");
                dlg.Close();
            });
        }
        ThemeManager.Apply(AppTheme.Performance);
    }

    /// <summary>Nothing covers the middle of the dialog, so the user can see and click it.</summary>
    private static void CheckOnTop(Window dlg, string when)
    {
        var p = dlg.PointToScreen(new System.Windows.Point(dlg.ActualWidth / 2, dlg.ActualHeight / 2));
        var hit = WindowFromPoint(new System.Drawing.Point((int)p.X, (int)p.Y));
        Check(hit == new System.Windows.Interop.WindowInteropHelper(dlg).Handle, $"{dlg.Title} is covered by another window ({when})");
    }

    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(System.Drawing.Point point);

    private static string HiddenAnswers()
    {
        using var db = new AppDbContext();
        var u = db.Users.Find(Session.UserId)!;
        return $"{u.Sex} {u.BirthDate:d} {u.Experience} {u.ActivityLevel} {u.TrainingDaysPerWeek} {u.WantsReadyWorkoutPlan} {u.WantsReadyMealPlan}";
    }

    /// <summary>Closes the next Windows message box of the app. False if none opens within 10 seconds.</summary>
    private static bool CloseMessageBox()
    {
        for (int i = 0; i < 50; i++)
        {
            Thread.Sleep(200);
            var box = FindWindow("#32770", "FitApp");
            if (box != IntPtr.Zero) return PostMessage(box, 0x0010 /* WM_CLOSE */, IntPtr.Zero, IntPtr.Zero);
        }
        return false;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string className, string title);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

    private static void CheckBirthDate(BirthDateInput input)
    {
        input.SelectedDate = new DateTime(2004, 2, 29);
        Named<System.Windows.Controls.ComboBox>(input, "YearBox").SelectedItem = 2003;
        Check(input.SelectedDate == new DateTime(2003, 2, 28), "29 February was kept in a non-leap year");
        Named<System.Windows.Controls.ComboBox>(input, "MonthBox").SelectedIndex = 0;
        Named<System.Windows.Controls.ComboBox>(input, "DayBox").SelectedItem = 31;
        Check(input.SelectedDate == new DateTime(2003, 1, 31), "31 January cannot be chosen");
    }

    /// <summary>The corner of each chart must have the card color of the theme, not white.</summary>
    private static void CheckChartBackground(ShellView shell, AppTheme theme)
    {
        foreach (var name in new[] { "WeightChart", "MuscleChart" })
        {
            var chart = Descendants<FrameworkElement>(shell).First(e => e.Name == name);
            var p = chart.PointToScreen(new System.Windows.Point(3, 3));
            using var bmp = new System.Drawing.Bitmap(1, 1);
            using var g = System.Drawing.Graphics.FromImage(bmp);
            g.CopyFromScreen((int)p.X, (int)p.Y, 0, 0, bmp.Size);
            var got = bmp.GetPixel(0, 0);
            var want = ThemeManager.Color("Surface");
            Check(Math.Abs(got.R - want.R) + Math.Abs(got.G - want.G) + Math.Abs(got.B - want.B) < 12, $"{name} background in {theme} is {got}, expected {want}");
        }
    }

    /// <summary>Snow, garland and tree show in the New Year theme and nowhere else.</summary>
    private static void CheckDecor(DependencyObject root, AppTheme theme)
    {
        foreach (var decor in Descendants<NewYearDecor>(root))
            Check(decor.Children.Count > 0 == (theme == AppTheme.NewYear), $"{decor.Kind} has {decor.Children.Count} parts in {theme}");
    }

    /// <summary>The window icon is lime in Performance, red in New Year and blue in the other themes.</summary>
    private static void CheckIcon(Window window, AppTheme theme)
    {
        var icon = new FormatConvertedBitmap((BitmapSource)window.Icon, PixelFormats.Bgra32, null, 0);
        var pixel = new byte[4];
        icon.CopyPixels(new Int32Rect(icon.PixelWidth / 2, icon.PixelHeight / 6, 1, 1), pixel, 4, 0);
        string color = pixel[0] > pixel[2] ? "blue" : pixel[1] > pixel[2] ? "lime" : "red";
        string want = theme switch { AppTheme.Performance => "lime", AppTheme.NewYear => "red", _ => "blue" };
        Check(color == want, $"The window icon in {theme} is {color}, expected {want}");
    }

    /// <summary>The video opened, so Windows can decode it (yuv444p files, for example, only show "No video").</summary>
    private static void CheckVideoPlays(object root, string what)
        => Check(Descendants<MediaElement>((DependencyObject)root).First().NaturalVideoWidth > 0, $"The {what} video did not open");

    private static Task AnswerLogout(ShellView shell, string answerKey)
        => WithDialog<Window>(() => Invoke(shell, "Logout_Click"), async dlg =>
        {
            await Task.Delay(300);
            Shot("25-logout");
            Descendants<Button>(dlg).First(b => (string)b.Content == Loc.T(answerKey)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        });

    /// <summary>Runs an action that opens a modal dialog and drives the dialog while it is open.</summary>
    private static async Task WithDialog<T>(Action open, Func<T, Task> drive) where T : Window
    {
        var done = new TaskCompletionSource();
        _ = Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.Background, async () =>
        {
            try
            {
                await Task.Delay(700);
                var dlg = Application.Current.Windows.OfType<T>().FirstOrDefault(w => w != Application.Current.MainWindow && w.IsVisible)
                          ?? throw new InvalidOperationException($"{typeof(T).Name} did not open");
                await drive(dlg);
                await Task.Delay(200);
                if (dlg.IsVisible) { Failures.Add($"{dlg.Title} stayed open"); dlg.Close(); }
                done.SetResult();
            }
            catch (Exception ex) { done.SetException(ex); }
        });
        open();
        await done.Task;
    }

    private static void SeedHistory()
    {
        using var db = new AppDbContext();
        int uid = Session.UserId;
        var exercises = db.Exercises.ToList();
        for (int d = 6; d >= 1; d--)
        {
            var date = DateTime.Today.AddDays(-d);
            db.WeightEntries.Add(new WeightEntry { UserId = uid, Date = date, WeightKg = 79.5 - 0.2 * (6 - d) });
            foreach (var food in db.Foods.OrderBy(f => f.Id).Skip(d).Take(5).ToList())
                db.MealEntries.Add(new MealEntry { UserId = uid, Date = date, Meal = MealType.Lunch, FoodId = food.Id, Grams = 220 + 20 * d });
            db.WorkoutSessions.Add(new WorkoutSession
            {
                UserId = uid, Name = "Full body", StartedAt = date.AddHours(18), DurationSeconds = 3000 + 60 * d,
                Exercises = exercises.Where((_, i) => i % 6 == d % 6 || i % 5 == 0).Select((x, i) => new SessionExercise
                {
                    ExerciseId = x.Id, Order = i,
                    Sets = Enumerable.Range(1, 3).Select(n => new SetEntry { SetNumber = n, Reps = 10, WeightKg = 40 }).ToList(),
                }).ToList(),
            });
        }
        db.SaveChanges();
    }

    private static void Shot(string name)
    {
        var win = Application.Current.MainWindow!;
        // An open dialog, not the window behind it: activating the disabled owner can put it in front of its dialog.
        (win.OwnedWindows.OfType<Window>().LastOrDefault(w => w.IsVisible) ?? win).Activate();
        var dpi = VisualTreeHelper.GetDpi(win);
        using var bmp = new System.Drawing.Bitmap((int)(SystemParameters.PrimaryScreenWidth * dpi.DpiScaleX), (int)(SystemParameters.PrimaryScreenHeight * dpi.DpiScaleY));
        using (var g = System.Drawing.Graphics.FromImage(bmp))
            g.CopyFromScreen(0, 0, 0, 0, bmp.Size);
        bmp.Save(Path.Combine(_out, name + ".png"), System.Drawing.Imaging.ImageFormat.Png);
    }

    private static void Check(bool ok, string message)
    {
        if (!ok) Failures.Add(message);
    }

    private static T Named<T>(FrameworkElement root, string name) where T : class
        => root.FindName(name) as T ?? throw new InvalidOperationException($"{name} not found");

    private static void Click(FrameworkElement root, string name)
        => Named<Button>(root, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static void Invoke(object target, string method)
        => target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(target, [target, new RoutedEventArgs()]);

    private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T t) yield return t;
            foreach (var x in Descendants<T>(child)) yield return x;
        }
    }
}
