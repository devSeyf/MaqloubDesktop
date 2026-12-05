using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Maqloub.Services.Localization;
using System;
using System.Runtime.InteropServices;

namespace Maqloub.Views;

/// <summary>
/// A small notification shown above the tray, without taking focus from the user's app.
/// </summary>
public partial class ToastWindow : Window
{
    private static ToastWindow? _current;
    private readonly DispatcherTimer _closeTimer;
    private Action? _action;

    private const int GwlExStyle = -20;
    private const long WsExNoActivate = 0x08000000;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern nint GetWindowLongPtr(nint window, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern nint SetWindowLongPtr(nint window, int index, nint value);

    public ToastWindow()
    {
        InitializeComponent();

        _closeTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        _closeTimer.Tick += (_, _) => Close();

        PointerPressed += (_, _) => Close();
        Opened += (_, _) =>
        {
            MakeNonActivating();
            PlaceAboveTray();
        };
        Closed += (_, _) =>
        {
            _closeTimer.Stop();
            if (_current == this)
                _current = null;
        };
    }

    /// <param name="actionText">Optional button text (e.g. "Undo"); <paramref name="action"/> runs when it's clicked.</param>
    public static void Show(string title, string message, bool isWarning = false, double seconds = 4,
                            string? actionText = null, Action? action = null)
    {
        _current?.Close();

        var toast = new ToastWindow();
        toast.TitleText.Text = title;
        toast.MessageText.Text = message;
        toast.MessageText.IsVisible = message.Length > 0;
        toast._action = action;
        toast.ActionButton.Content = actionText;
        toast.ActionButton.IsVisible = actionText is not null && action is not null;
        toast.FlowDirection = Loc.Instance.Direction;
        toast.AccentDot.Background = isWarning
            ? new SolidColorBrush(Color.Parse("#FFB347"))
            : new SolidColorBrush(Color.Parse("#7C74FF"));
        toast._closeTimer.Interval = TimeSpan.FromSeconds(seconds);

        _current = toast;
        toast.Show();
        toast._closeTimer.Start();
    }

    /// <summary>Closes the toast that is showing, if any.</summary>
    public static void CloseCurrent() => _current?.Close();

    private void ActionButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var action = _action;
        Close();
        action?.Invoke();
    }

    // Clicking the toast (or its button) must not take focus from the user's app,
    // so the Undo keys still go to the app the text is in.
    private void MakeNonActivating()
    {
        if (!OperatingSystem.IsWindows() || TryGetPlatformHandle() is not { Handle: var handle } || handle == 0)
            return;

        var style = (long)GetWindowLongPtr(handle, GwlExStyle);
        SetWindowLongPtr(handle, GwlExStyle, (nint)(style | WsExNoActivate));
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
