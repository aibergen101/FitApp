# FitApp

An offline desktop fitness app written in C#. It helps people train correctly and eat for their goal:
build muscle, get stronger, lose weight, recompose or maintain. Everything runs locally; no internet needed.

![Home, Progress, Exercises and Calendar in the Performance theme](docs/screenshots.jpg)

## Run it

Requirements: Windows 10/11 and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
(or Visual Studio 2022 17.8+ with the ".NET desktop development" workload).

```
dotnet run --project src/FitApp
```

Or open `FitApp.sln` in Visual Studio and press F5. The first start creates the database and fills it with the basic foods and exercises.

## Tech stack

| Part | Choice |
|---|---|
| UI | WPF on .NET 8 |
| Database | SQLite through Entity Framework Core 8 (`%LocalAppData%\FitApp\fitapp.db`) |
| Charts | LiveCharts2 (SkiaSharp) |
| Passwords | PBKDF2-SHA256, 100 000 iterations, random 16-byte salt per user |
| Videos | Real stock footage from Mixkit and Pexels (`Assets/Videos/CREDITS.md`); H.264 MP4, silent, seamless loop |

## Features

- The app opens **full screen**, over the taskbar, with its own minimize, window and close buttons in the top corner. The window button or F11 switches to a normal window; maximizing it or F11 goes back.
- **Welcome page** with a looping intro video, language picker, Log in / Sign up.
- **Sign up questionnaire** (5 steps): account, body data and units, goal + target weight, experience / activity / training days, and preferences (ready training plan or own; suggested meal plan or own). Each step has a short motivating line; the birth date is picked from day / month / year lists.
- **Ready training plan**: full-body (2–3 days), upper/lower (4 days) or push/pull/legs (5–6 days), with sets and reps adjusted to the goal and experience, planned on the calendar for 4 weeks.
- **Home**: greets the user by name; start today's planned workout, a saved workout or an empty workout; calories today against the target; recent workouts with their notes.
- **Workout session**: timer (pause/resume), a set table (reps and weight) per exercise, add/remove sets and exercises, notes, *Save as a workout* (reusable template) and *Finish* (saves the session and all its sets).
- **Exercises**: 24 built-in exercises grouped by muscle (chest, back, legs, shoulders, arms, core), each with step-by-step technique, key tips, common mistakes and a looping technique video. Users can add custom exercises (with their own video file).
- **Nutrition**: breakfast, lunch, dinner and snacks; 50 basic foods; custom foods with calories, protein, carbs, fat and fiber per 100 g; daily macro and fiber bars, recommended water per day; suggested meal plan scaled to the calorie target.
- **Calculator**: calories (Mifflin–St Jeor × activity, adjusted for the goal), protein, carbs and fats.
- **Calendar**: custom month grid (42 day squares, Monday first). Each day shows its planned workout, ✓ when done, or "Missed". Clicking a day opens a side panel to plan or remove workouts (today and later), start today's plan, or review finished workouts (duration, sets, volume, notes).
- **Progress**: weight line with dashed target line and a *Today's weight* input (updates the profile); muscle-focus donut (sets per muscle group) with a small table; workout history (count, total/average time, total volume = reps × weight); calories per day as bars with a dashed target; *Last 7 days / Last 30 days* switch; chart colors follow the theme.
- **Profile**: photo, name, height, weight, target weight and goal at the top; the rarely changed answers (sex, birth date, experience, activity, training days, plan choices) open in a small window with *More details* and are saved there; the password form opens with its own button; BMI with its category and the daily targets recalculate live while typing; changing the password checks the current one and stores a new salted hash.
- **Settings** (apply and save instantly): theme (Performance, the default: near-black with neon lime; Dark; Light; New Year: dark pine, berry red and gold with light snow, a garland and a small tree; the same element shapes in all of them), units (kg/lb, cm/in), language (English default, Arabic, Turkish, French). Arabic mirrors the whole window right-to-left; charts, videos and the photo stay unmirrored. The window and taskbar icon follows the theme: lime in Performance, red in New Year, blue in Dark and Light.
- **Log out** asks for confirmation first.
- The database always stores **kg and cm**; units are converted only for display, so switching never causes rounding drift.

## Project layout

```
src/FitApp/
  Models/          Entities (User, Exercise, Food, WorkoutSession, ...) and enums
  Data/            EF Core DbContext, first-run seeder, Seed/*.json (foods + exercises)
  Services/        Calculator, units, password hashing, plans, themes, navigation, queries
  Localization/    Loc (language switching, RTL) and Strings.cs (all texts in 4 languages)
  Themes/          Performance / Dark / Light / NewYear (colors only) + Styles.xaml (control styles and corner radii for every theme)
  Controls/        LoopingVideo (muted looping MediaElement), BirthDateInput (day / month / year lists)
  ViewModels/      Workout session rows (sets)
  Views/           Pages (Welcome, Login, SignUp, Shell, Home, WorkoutSession, Exercises,
                   Nutrition, Calculator, Calendar, Progress, Profile, Settings) and dialogs
  Assets/Videos/   intro.mp4 + one technique video per exercise; CREDITS.md lists the sources
tests/
  FitApp.UiSmoke/  Opens the app on Windows, walks through every page and saves screenshots (runs in CI)
tools/
  exercise_content.py, food_content.py   Source of the seed data (edit here)
  build_seed.py                          Rebuilds Data/Seed/*.json
```

## Changing content

- **Texts**: add or edit a line in `src/FitApp/Localization/Strings.cs` (English, Arabic, Turkish, French).
- **Foods / exercises**: edit `tools/food_content.py` or `tools/exercise_content.py`, run `python tools/build_seed.py`. A new built-in exercise also needs a video named after its key. New exercises are added at the next start; to load changed foods or texts, delete `%LocalAppData%\FitApp\fitapp.db`.
- **Videos**: replace the MP4 with the same file name in `Assets/Videos` (H.264, yuv420p, 1280x720, 4-10 s).

- **Themes**: change the colors in `Themes/Performance.xaml`, `Dark.xaml`, `Light.xaml` or `NewYear.xaml`; all of them must define the same keys. Shapes are set once in `Styles.xaml`. The New Year snow, garland and tree are in `Controls/NewYearDecor.cs`.

Note: the schema is created with `EnsureCreated`, without migrations. If the tables of an existing `fitapp.db` don't match the app, the file is renamed to `fitapp.db.old-<date>` and an empty database is created, so old accounts don't carry over. The check is `SchemaMatches` in `Data/DbSeeder.cs`; add new `User` columns to it.

## Checks

GitHub Actions (`.github/workflows/build.yml`) builds every pull request and every push to `main` on Windows, then runs `tests/FitApp.UiSmoke`:
it opens the real app at 1024x768 and 1920x1080, signs up, visits every page in every theme and language, and uploads the screenshots as an artifact.
It uses the normal database path and refuses to run if FitApp accounts already exist on the PC.
