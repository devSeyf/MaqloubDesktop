using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Maqloub;
using Maqloub.Models;
using Maqloub.Services.Localization;
using Maqloub.Views;

// Renders Maqloub windows to PNG without showing anything on screen.
// Usage: dotnet run --project tools/Maqloub.Snapshots -- [ui|icon|store] [outputFolder]
// "icon" draws the app icon at 1024px; tools/generate-icons.ps1 turns it into every size the app needs.

var mode = args.Length > 0 ? args[0] : "ui";
var root = FindRepoRoot();
var output = args.Length > 1 ? Path.GetFullPath(args[1]) : Path.Combine(root, "artifacts", "snapshots");
Directory.CreateDirectory(output);

// Use a private settings folder so the user's real settings are never read or written.
var settingsDir = Path.Combine(Path.GetTempPath(), "maqloub-snapshots-settings");
Environment.SetEnvironmentVariable("MAQLOUB_SETTINGS_DIR", settingsDir);

AppBuilder.Configure<App>()
    .UseSkia()
    .UseHarfBuzz()
    .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
    .WithInterFont()
    .SetupWithoutStarting();

// The app's async code continues on Avalonia's dispatcher, so the work must run inside its loop.
var exitCode = 0;
using var done = new CancellationTokenSource();

Dispatcher.UIThread.Post(async () =>
{
    try
    {
        exitCode = await Run(mode);
    }
    catch (Exception exception)
    {
        Console.Error.WriteLine(exception);
        exitCode = 1;
    }
    finally
    {
        done.Cancel();
    }
});

Dispatcher.UIThread.MainLoop(done.Token);
return exitCode;

async Task<int> Run(string mode)
{
    switch (mode)
    {
        case "ui":
            foreach (var language in new[] { "en", "ar" })
            {
                await RenderMainWindow(language, firstRun: true, Path.Combine(output, $"settings-firstrun-{language}.png"));
                await RenderMainWindow(language, firstRun: false, Path.Combine(output, $"settings-running-{language}.png"));
                RenderToast(language, Path.Combine(output, $"toast-{language}.png"));
                RenderToast(language, Path.Combine(output, $"toast-admin-{language}.png"), admin: true);
                RenderToast(language, Path.Combine(output, $"toast-undo-{language}.png"), undo: true);
            }
            break;

        case "store":
            // Uses the window snapshots, so render them first.
            await Run("ui");
            foreach (var language in new[] { "en", "ar" })
            {
                RenderStoreHero(language, Path.Combine(output, $"store-1-{language}.png"));
                RenderStoreDemo(language, Path.Combine(output, $"store-2-{language}.png"));
            }
            break;

        case "icon":
            RenderIcon(simple: false, 1024, Path.Combine(output, "icon-1024.png"));
            RenderIcon(simple: true, 1024, Path.Combine(output, "icon-small-1024.png"));
            break;

        default:
            Console.Error.WriteLine($"Unknown mode '{mode}'.");
            return 1;
    }

    Console.WriteLine($"Snapshots written to {output}");
    return 0;
}

async Task RenderMainWindow(string language, bool firstRun, string path)
{
    PrepareSettings(firstRun ? null : new AppSettings
    {
        FirstLayoutId = "00000401",
        SecondLayoutId = "0000041F",
        ShortcutKey = "Space",
        ShortcutModifiers = "Control, Shift",
        StartWithWindows = true,
        SwitchLayoutAfterFlip = true,
        ExcludedApps = new() { "valorant.exe", "cs2.exe" },
        UiLanguage = language
    });

    var window = new MainWindow();
    await window.InitializeAsync();
    Loc.Instance.SetLanguage(language);

    if (!firstRun)
    {
        // Headless has no real window handle, so the global shortcut can't be registered.
        // Show the "running" state the user would see.
        SetPrivateField(window, "_activeShortcutText", "Ctrl + Shift + Space");
        InvokePrivate(window, "SetRunning", true);
        HideControl(window, "StatusTextBlock");
    }

    window.Show();
    Save(window, path);
    window.Close();
}

void RenderToast(string language, string path, bool admin = false, bool undo = false)
{
    Loc.Instance.SetLanguage(language);
    var s = Loc.Instance.S;

    if (undo)
        ToastWindow.Show(s.FlippedToastTitle("Arapça (101)"), s.FlippedToastText, seconds: 60, actionText: s.Undo, action: () => { });
    else if (admin)
        ToastWindow.Show(s.AdminToastTitle, s.AdminToastText, isWarning: true, seconds: 60);
    else
        ToastWindow.Show(s.RunningToastTitle, s.RunningToastText("Ctrl + Shift + Space"), seconds: 60);
    var toast = (Window)typeof(ToastWindow)
        .GetField("_current", BindingFlags.NonPublic | BindingFlags.Static)!
        .GetValue(null)!;

    Save(toast, path);
    toast.Close();
}

// ---- Microsoft Store screenshots (1920x1080) ----

void RenderStoreHero(string language, string path)
{
    var ar = language == "ar";
    var text = new StackPanel
    {
        Spacing = 28,
        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
        Children =
        {
            StoreText(ar ? "كتبت على لغة الكيبورد الغلط؟" : "Typed on the wrong keyboard layout?", 64, bold: true),
            StoreText(ar ? "حدد النص واضغط اختصاراً واحداً، ومقلوب يصلحه فوراً." : "Select the text, press one shortcut, and Maqloub fixes it.", 34, opacity: 0.85),
            StoreBullets(ar
                ? new[] { "يعمل مع أي لغتين مثبتتين في Windows", "يبدّل لغة الكيبورد تلقائياً بعد القلب", "واجهة بالعربي والإنجليزي", "كل شيء يعمل على جهازك، بدون إنترنت" }
                : new[] { "Works with any two Windows keyboard layouts", "Switches your keyboard layout for you", "English and Arabic interface", "Runs fully offline on your PC" })
        }
    };

    var shot = StoreImage(Path.Combine(output, $"settings-running-{language}.png"), 840 * 1.15, radius: 12);
    RenderStoreCanvas(ar, text, shot, path);
}

void RenderStoreDemo(string language, string path)
{
    var ar = language == "ar";
    var demo = new StackPanel
    {
        Spacing = 40,
        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
        Children =
        {
            StoreText(ar ? "من هذا... إلى هذا، بضغطة واحدة" : "From this... to this, in one press", 60, bold: true),
            StoreFlip("lvpfh fhguhgl", "مرحبا بالعالم", ar),
            StoreFlip("اثممخ صخقمي", "hello world", ar),
            StoreText(ar ? "اضغط الاختصار مرة ثانية للتراجع." : "Press the shortcut again to undo.", 32, opacity: 0.8)
        }
    };

    var toast = StoreImage(Path.Combine(output, $"toast-{language}.png"), 87 * 2.2, inset: 8, radius: 14);
    RenderStoreCanvas(ar, demo, toast, path);
}

void RenderStoreCanvas(bool rtl, Control text, Control picture, string path)
{
    var grid = new Grid
    {
        ColumnDefinitions = new ColumnDefinitions("*,Auto"),
        Margin = new Thickness(140, 0),
        FlowDirection = rtl ? Avalonia.Media.FlowDirection.RightToLeft : Avalonia.Media.FlowDirection.LeftToRight
    };
    text.Margin = new Thickness(0, 0, 80, 0); // mirrored automatically on the RTL page
    Grid.SetColumn(picture, 1);
    picture.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
    grid.Children.Add(text);
    grid.Children.Add(picture);

    var root = new Border
    {
        Width = 1920, Height = 1080,
        Background = new Avalonia.Media.LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
            GradientStops = { new(Avalonia.Media.Color.Parse("#2A2470"), 0), new(Avalonia.Media.Color.Parse("#111115"), 0.75) }
        },
        Child = grid
    };

    var window = new Window { Width = 1920, Height = 1080, Content = root };
    window.Show();
    Save(window, path);
    window.Close();
}

static TextBlock StoreText(string text, double size, bool bold = false, double opacity = 1) => new()
{
    Text = text,
    FontSize = size,
    FontWeight = bold ? Avalonia.Media.FontWeight.Bold : Avalonia.Media.FontWeight.Normal,
    Foreground = Avalonia.Media.Brushes.White,
    Opacity = opacity,
    TextWrapping = Avalonia.Media.TextWrapping.Wrap
};

static StackPanel StoreBullets(string[] items)
{
    var panel = new StackPanel { Spacing = 16, Margin = new Thickness(0, 20, 0, 0) };
    foreach (var item in items)
    {
        panel.Children.Add(new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            Spacing = 18,
            Children =
            {
                new Avalonia.Controls.Shapes.Ellipse
                {
                    Width = 14, Height = 14,
                    Fill = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse("#7C74FF")),
                    VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
                },
                StoreText(item, 30, opacity: 0.92)
            }
        });
    }
    return panel;
}

static Control StoreFlip(string before, string after, bool rtl)
{
    Border Box(string value, bool good) => new()
    {
        CornerRadius = new CornerRadius(18),
        Padding = new Thickness(36, 22),
        Background = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse(good ? "#7C74FF" : "#24242C")),
        BorderBrush = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse(good ? "#9A93FF" : "#3A3A46")),
        BorderThickness = new Thickness(2),
        Child = new TextBlock
        {
            Text = value, FontSize = 44,
            Foreground = Avalonia.Media.Brushes.White,
            FontWeight = good ? Avalonia.Media.FontWeight.SemiBold : Avalonia.Media.FontWeight.Normal,
            Opacity = good ? 1 : 0.7,
            // Keep each sample in its own direction, whatever the page direction is.
            FlowDirection = Avalonia.Media.FlowDirection.LeftToRight
        }
    };

    return new StackPanel
    {
        Orientation = Avalonia.Layout.Orientation.Horizontal,
        Spacing = 28,
        Children =
        {
            Box(before, good: false),
            new TextBlock
            {
                // The row runs right-to-left on the Arabic page, so the arrow must point left there.
                Text = rtl ? "←" : "→", FontSize = 48, Foreground = Avalonia.Media.Brushes.White,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            },
            Box(after, good: true)
        }
    };
}

// inset/radius: the toast window has a transparent 8px margin (black in the capture) around a 14px-radius card.
static Control StoreImage(string file, double height, int inset = 0, double radius = 16)
{
    var bitmap = new Bitmap(file);
    var crop = new PixelRect(inset, inset, bitmap.PixelSize.Width - 2 * inset, bitmap.PixelSize.Height - 2 * inset);
    var scale = height / crop.Height;

    return new Border
    {
        CornerRadius = new CornerRadius(radius * scale),
        ClipToBounds = true,
        BoxShadow = Avalonia.Media.BoxShadows.Parse("0 24 60 0 #80000000"),
        Child = new Image
        {
            Source = new CroppedBitmap(bitmap, crop),
            Height = height,
            Width = crop.Width * scale,
            // Screenshots are never mirrored in RTL.
            FlowDirection = Avalonia.Media.FlowDirection.LeftToRight
        }
    };
}

// The app icon: two keycaps (Latin "A" behind, Arabic "ع" in front) with flip arrows, on the app's purple.
// "simple" drops the arrows and back key so the icon still reads at 16-32 px (tray, taskbar).
void RenderIcon(bool simple, int size, string path)
{
    const double S = 1024;
    var canvas = new Avalonia.Controls.Canvas { Width = S, Height = S };

    canvas.Children.Add(new Avalonia.Controls.Shapes.Rectangle
    {
        Width = S, Height = S, RadiusX = 230, RadiusY = 230,
        Fill = new Avalonia.Media.LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
            GradientStops = { new(Avalonia.Media.Color.Parse("#9089FF"), 0), new(Avalonia.Media.Color.Parse("#5A50E6"), 1) }
        }
    });

    var purple = Avalonia.Media.Color.Parse("#5148D6");

    if (simple)
    {
        AddKey(canvas, 212, 190, 600, Avalonia.Media.Brushes.White, Avalonia.Media.Color.Parse("#C9C5FF"),
            "ع", new Avalonia.Media.SolidColorBrush(purple), 400, arabic: true);
    }
    else
    {
        AddKey(canvas, 140, 130, 430, new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.FromArgb(70, 255, 255, 255)),
            Avalonia.Media.Color.FromArgb(40, 30, 20, 120), "A", Avalonia.Media.Brushes.White, 250, arabic: false);
        AddKey(canvas, 454, 444, 430, Avalonia.Media.Brushes.White, Avalonia.Media.Color.Parse("#C9C5FF"),
            "ع", new Avalonia.Media.SolidColorBrush(purple), 290, arabic: true);

        AddStroke(canvas, "M 630 200 Q 834 200 834 380 M 774 330 L 834 392 L 894 330");
        AddStroke(canvas, "M 394 824 Q 190 824 190 644 M 130 694 L 190 632 L 250 694");
    }

    var window = new Window
    {
        Width = S, Height = S,
        Background = Avalonia.Media.Brushes.Transparent,
        TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent },
        Content = canvas
    };
    window.Show();
    Dispatcher.UIThread.RunJobs();
    AvaloniaHeadlessPlatform.ForceRenderTimerTick();

    // Render the canvas directly so the PNG keeps its transparent corners.
    using var bitmap = new RenderTargetBitmap(new PixelSize(size, size), new Vector(96.0 * size / S, 96.0 * size / S));
    bitmap.Render(canvas);
    bitmap.Save(path);
    window.Close();
    Console.WriteLine($"  {Path.GetFileName(path)}  ({size}x{size})");
}

static void AddKey(Avalonia.Controls.Canvas canvas, double x, double y, double side, Avalonia.Media.IBrush face,
    Avalonia.Media.Color lip, string letter, Avalonia.Media.IBrush letterBrush, double fontSize, bool arabic)
{
    var radius = side * 0.22;
    var depth = side * 0.07;

    // Lip (the key's side), then the face slightly above it.
    var lipRect = new Avalonia.Controls.Shapes.Rectangle
    {
        Width = side, Height = side, RadiusX = radius, RadiusY = radius,
        Fill = new Avalonia.Media.SolidColorBrush(lip)
    };
    Avalonia.Controls.Canvas.SetLeft(lipRect, x);
    Avalonia.Controls.Canvas.SetTop(lipRect, y + depth);
    canvas.Children.Add(lipRect);

    var faceBorder = new Border
    {
        Width = side, Height = side, CornerRadius = new CornerRadius(radius),
        Background = face,
        Child = new TextBlock
        {
            Text = letter,
            FontSize = fontSize,
            FontWeight = Avalonia.Media.FontWeight.Bold,
            FontFamily = arabic ? new Avalonia.Media.FontFamily("Segoe UI") : new Avalonia.Media.FontFamily("fonts:Inter#Inter"),
            Foreground = letterBrush,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            // Arabic glyphs sit high in the line box; nudge them to look centred.
            Margin = arabic ? new Thickness(0, 0, 0, fontSize * 0.2) : new Thickness(0, 0, 0, fontSize * 0.04)
        }
    };
    Avalonia.Controls.Canvas.SetLeft(faceBorder, x);
    Avalonia.Controls.Canvas.SetTop(faceBorder, y);
    canvas.Children.Add(faceBorder);
}

static void AddStroke(Avalonia.Controls.Canvas canvas, string data) =>
    canvas.Children.Add(new Avalonia.Controls.Shapes.Path
    {
        Data = Avalonia.Media.Geometry.Parse(data),
        Stroke = Avalonia.Media.Brushes.White,
        StrokeThickness = 46,
        StrokeLineCap = Avalonia.Media.PenLineCap.Round,
        StrokeJoin = Avalonia.Media.PenLineJoin.Round
    });

void Save(Window window, string path)
{
    Dispatcher.UIThread.RunJobs();
    AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    using WriteableBitmap? frame = window.CaptureRenderedFrame();

    if (frame is null)
        throw new InvalidOperationException($"Nothing was rendered for {Path.GetFileName(path)}");

    frame.Save(path);
    Console.WriteLine($"  {Path.GetFileName(path)}  ({frame.PixelSize.Width}x{frame.PixelSize.Height})");
}

void PrepareSettings(AppSettings? settings)
{
    if (Directory.Exists(settingsDir))
        Directory.Delete(settingsDir, recursive: true);
    Directory.CreateDirectory(settingsDir);

    if (settings is not null)
        File.WriteAllText(Path.Combine(settingsDir, "settings.json"), System.Text.Json.JsonSerializer.Serialize(settings));
}

static void SetPrivateField(object target, string name, object value) =>
    target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(target, value);

static void InvokePrivate(object target, string name, params object[] arguments) =>
    target.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(target, arguments);

static void HideControl(Window window, string name)
{
    if (window.FindControl<Control>(name) is { } control)
        control.IsVisible = false;
}

static string FindRepoRoot()
{
    var directory = new DirectoryInfo(AppContext.BaseDirectory);
    while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Maqloub.csproj")))
        directory = directory.Parent;
    return directory?.FullName ?? Directory.GetCurrentDirectory();
}
