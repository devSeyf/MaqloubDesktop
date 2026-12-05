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

    // A tall copy that shows every card at once (for reviewing the UI, not for the Store).
    if (!firstRun)
    {
        window.Height = 1700;
        Save(window, path.Replace(".png", "-full.png"));
    }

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

// The app icon: Maqloub's mascot, a spatula ("it flips things") with a cheeky cartoon face.
// "simple" is the version for 16-24 px: no face details, just the shape, so it stays readable in the tray.
void RenderIcon(bool simple, int size, string path)
{
    const double S = 1024;
    var ink = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse("#1B1B2A"));
    var outline = simple ? 44.0 : 26.0;

    var steel = new Avalonia.Media.LinearGradientBrush
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
        GradientStops = { new(Avalonia.Media.Color.Parse("#EEF3FA"), 0), new(Avalonia.Media.Color.Parse("#B4C3D8"), 1) }
    };
    var handle = new Avalonia.Media.LinearGradientBrush
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
        GradientStops = { new(Avalonia.Media.Color.Parse("#9C95FF"), 0), new(Avalonia.Media.Color.Parse("#5A50E6"), 1) }
    };

    // Drawn standing up, then tilted like a spatula hanging on the wall.
    var body = new Avalonia.Controls.Canvas
    {
        Width = S, Height = S,
        RenderTransform = new Avalonia.Media.TransformGroup
        {
            Children =
            {
                new Avalonia.Media.ScaleTransform(0.9, 0.9),
                new Avalonia.Media.RotateTransform(38)
            }
        },
        RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative)
    };

    void Shape(string data, Avalonia.Media.IBrush? fill, double stroke)
    {
        body.Children.Add(new Avalonia.Controls.Shapes.Path
        {
            Data = Avalonia.Media.Geometry.Parse(data),
            Fill = fill,
            Stroke = stroke > 0 ? ink : null,
            StrokeThickness = stroke,
            StrokeLineCap = Avalonia.Media.PenLineCap.Round,
            StrokeJoin = Avalonia.Media.PenLineJoin.Round
        });
    }

    // Handle, metal ring, neck, head.
    Shape("M 512 40 C 548 40 568 60 568 96 L 568 330 L 456 330 L 456 96 C 456 60 476 40 512 40 Z", handle, outline);
    if (!simple)
        Shape("M 486 92 L 486 300", new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.FromArgb(0, 0, 0, 0)), 0);
    Shape("M 446 326 L 578 326 L 578 372 L 446 372 Z", steel, outline);
    Shape("M 486 372 L 538 372 L 546 520 L 478 520 Z", steel, outline);
    Shape("M 384 506 L 640 506 Q 680 506 686 546 L 728 892 Q 736 962 666 962 L 358 962 Q 288 962 296 892 L 338 546 Q 344 506 384 506 Z", steel, outline);

    if (!simple)
    {
        // Handle shine.
        body.Children.Add(new Avalonia.Controls.Shapes.Path
        {
            Data = Avalonia.Media.Geometry.Parse("M 486 100 L 486 290"),
            Stroke = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.FromArgb(110, 255, 255, 255)),
            StrokeThickness = 18,
            StrokeLineCap = Avalonia.Media.PenLineCap.Round
        });

        // Eyes: white, thick outline, pupils glancing to the side.
        Shape("M 450 612 C 492 612 512 660 512 706 C 512 752 492 790 450 790 C 408 790 388 752 388 706 C 388 660 408 612 450 612 Z", Avalonia.Media.Brushes.White, 20);
        Shape("M 576 612 C 618 612 638 660 638 706 C 638 752 618 790 576 790 C 534 790 514 752 514 706 C 514 660 534 612 576 612 Z", Avalonia.Media.Brushes.White, 20);
        Shape("M 476 664 C 500 664 510 690 510 716 C 510 742 500 764 476 764 C 452 764 442 742 442 716 C 442 690 452 664 476 664 Z", ink, 0);
        Shape("M 602 664 C 626 664 636 690 636 716 C 636 742 626 764 602 764 C 578 764 568 742 568 716 C 568 690 578 664 602 664 Z", ink, 0);
        Shape("M 484 694 m -11 0 a 11 11 0 1 0 22 0 a 11 11 0 1 0 -22 0", Avalonia.Media.Brushes.White, 0);
        Shape("M 610 694 m -11 0 a 11 11 0 1 0 22 0 a 11 11 0 1 0 -22 0", Avalonia.Media.Brushes.White, 0);

        // Eyebrows: one down, one cocked up - the cheeky look.
        Shape("M 398 596 Q 446 572 500 612", null, 24);
        Shape("M 530 600 Q 584 548 640 572", null, 24);

        // Smirk with a dimple.
        Shape("M 446 846 Q 530 900 618 830", null, 22);
        Shape("M 606 818 Q 626 826 628 846", null, 16);
    }
    else
    {
        // Small sizes: the slots of a real spatula read better than a tiny face.
        Shape("M 440 600 L 430 880", null, 40);
        Shape("M 512 600 L 512 880", null, 40);
        Shape("M 584 600 L 594 880", null, 40);
    }

    var canvas = new Avalonia.Controls.Canvas { Width = S, Height = S };
    canvas.Children.Add(body);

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

    // Render the canvas directly so the PNG keeps its transparent background.
    using var bitmap = new RenderTargetBitmap(new PixelSize(size, size), new Vector(96.0 * size / S, 96.0 * size / S));
    bitmap.Render(canvas);
    bitmap.Save(path);
    window.Close();
    Console.WriteLine($"  {Path.GetFileName(path)}  ({size}x{size})");
}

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
