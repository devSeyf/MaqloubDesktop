using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Maqloub.Services.Localization;
using System;

namespace Maqloub.Views;

/// <summary>
/// A small notification shown above the tray, without taking focus from the user's app.
/// </summary>
public partial class ToastWindow : Window
{
    private static ToastWindow? _current;
    private readonly DispatcherTimer _closeTimer;

    public ToastWindow()
    {
        InitializeComponent();

        _closeTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        _closeTimer.Tick += (_, _) => Close();

        PointerPressed += (_, _) => Close();
        Opened += (_, _) => PlaceAboveTray();
        Closed += (_, _) =>
        {
            _closeTimer.Stop();
            if (_current == this)
                _current = null;
        };
    }

    public static void Show(string title, string message, bool isWarning = false, double seconds = 4)
    {
        _current?.Close();

        var toast = new ToastWindow();
        toast.TitleText.Text = title;
        toast.MessageText.Text = message;
        toast.FlowDirection = Loc.Instance.Direction;
        toast.AccentDot.Background = isWarning
            ? new SolidColorBrush(Color.Parse("#FFB347"))
            : new SolidColorBrush(Color.Parse("#7C74FF"));
        toast._closeTimer.Interval = TimeSpan.FromSeconds(seconds);

        _current = toast;
        toast.Show();
        toast._closeTimer.Start();
    }

    private void PlaceAboveTray()
    {
        var screen = Screens.Primary;
        if (screen is null)
            return;

        var area = screen.WorkingArea;
        var scale = screen.Scaling;
        var width = (int)(Bounds.Width * scale);
        var height = (int)(Bounds.Height * scale);
        var margin = (int)(12 * scale);

        Position = new PixelPoint(area.Right - width - margin, area.Bottom - height - margin);
    }
}
