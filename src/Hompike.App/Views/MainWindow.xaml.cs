using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using MouseButtonEventArgs = System.Windows.Input.MouseButtonEventArgs;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;
using Hompike.App.Domain;
using Hompike.App.Models;
using Hompike.App.Services;

namespace Hompike.App.Views;

public partial class MainWindow : Window
{
    private readonly CharacterEngine _engine = new();
    private readonly AppSettings _settings;
    private readonly Forms.NotifyIcon _trayIcon;
    private readonly Forms.ToolStripMenuItem _pauseItem;
    private readonly Forms.ToolStripMenuItem _startupItem;
    private readonly DispatcherTimer _showAgainTimer = new();
    private bool _allowExit;
    private bool _mouseIsInside;
    private CharacterState _lastRenderedState = CharacterState.Standing;
    private double _lastFacingDirection = 1;

    private static readonly NativePoint[] DogRegion =
    [
        new(5, 157), new(14, 141), new(38, 129), new(72, 124),
        new(88, 110), new(96, 91), new(126, 78), new(172, 70),
        new(222, 71), new(266, 76), new(306, 87), new(326, 94),
        new(327, 70), new(339, 48), new(358, 31), new(383, 25),
        new(410, 29), new(435, 44), new(454, 70), new(473, 105),
        new(479, 120), new(469, 137), new(449, 151), new(435, 153),
        new(427, 181), new(423, 239), new(407, 259), new(382, 267),
        new(365, 259), new(359, 236), new(348, 220), new(332, 222),
        new(326, 251), new(307, 267), new(282, 267), new(266, 255),
        new(266, 223), new(218, 219), new(172, 216), new(158, 252),
        new(140, 266), new(115, 264), new(97, 251), new(99, 229),
        new(87, 216), new(61, 202), new(36, 185), new(18, 175)
    ];

    public MainWindow()
    {
        InitializeComponent();

        _settings = SettingsStore.Load();
        _engine.SetMovementEnabled(_settings.MovementEnabled);
        _engine.FrameUpdated += OnFrameUpdated;

        _pauseItem = new Forms.ToolStripMenuItem("Pause wandering")
        {
            CheckOnClick = true,
            Checked = !_settings.MovementEnabled
        };
        _pauseItem.CheckedChanged += (_, _) =>
        {
            _settings.MovementEnabled = !_pauseItem.Checked;
            _engine.SetMovementEnabled(_settings.MovementEnabled);
            SettingsStore.Save(_settings);
        };

        _startupItem = new Forms.ToolStripMenuItem("Start with Windows")
        {
            CheckOnClick = true,
            Checked = _settings.StartWithWindows
        };
        _startupItem.CheckedChanged += (_, _) => SetStartup(_startupItem.Checked);

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add(new Forms.ToolStripMenuItem("Show dachshund", null, (_, _) => ShowDog()));
        menu.Items.Add(_pauseItem);
        menu.Items.Add(_startupItem);

        var previewMenu = new Forms.ToolStripMenuItem("Preview animation");
        foreach (var state in Enum.GetValues<CharacterState>())
        {
            var label = state == CharacterState.MouseReaction ? "Mouse reaction" : state.ToString();
            var stateItem = new Forms.ToolStripMenuItem(label);
            stateItem.Click += (_, _) =>
            {
                ShowDog();
                _engine.PreviewState(state);
            };
            previewMenu.DropDownItems.Add(stateItem);
        }
        menu.Items.Add(previewMenu);

        menu.Items.Add(new Forms.ToolStripMenuItem("Hide for 1 hour", null, (_, _) => HideTemporarily()));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(new Forms.ToolStripMenuItem("Exit Hompike", null, (_, _) => ExitApplication()));

        _trayIcon = new Forms.NotifyIcon
        {
            Icon = Drawing.SystemIcons.Application,
            Text = "Hompike - Dachshund Companion",
            ContextMenuStrip = menu,
            Visible = true
        };
        _trayIcon.DoubleClick += (_, _) => ShowDog();

        _showAgainTimer.Interval = TimeSpan.FromHours(1);
        _showAgainTimer.Tick += (_, _) =>
        {
            _showAgainTimer.Stop();
            ShowDog();
        };
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        var workArea = SystemParameters.WorkArea;
        Left = Math.Max(workArea.Left, workArea.Right - Width - 12);
        Top = Math.Max(workArea.Top, workArea.Bottom - Height - 4);

        _engine.Start();

        if (Environment.GetCommandLineArgs().Contains("--background", StringComparer.OrdinalIgnoreCase))
            Hide();
    }

    private void Window_SourceInitialized(object? sender, EventArgs e)
    {
        ApplyDogWindowRegion();
    }

    private void ApplyDogWindowRegion(double facingDirection = 1)
    {
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        var dpi = System.Windows.Media.VisualTreeHelper.GetDpi(this).DpiScaleX;
        var points = DogRegion
            .Select(point => new NativePoint(
                (int)Math.Round((facingDirection < 0 ? 240 - point.X : point.X) * dpi),
                (int)Math.Round(point.Y * dpi)))
            .ToArray();

        var region = CreatePolygonRgn(points, points.Length, 1);
        if (region == IntPtr.Zero)
            return;

        if (SetWindowRgn(hwnd, region, true) == 0)
            DeleteObject(region);
    }

    private void ApplyRollingWindowRegion()
    {
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        var dpi = System.Windows.Media.VisualTreeHelper.GetDpi(this).DpiScaleX;
        var region = CreateEllipticRgn(
            (int)Math.Round(55 * dpi),
            (int)Math.Round(19 * dpi),
            (int)Math.Round(187 * dpi),
            (int)Math.Round(126 * dpi));

        if (region != IntPtr.Zero && SetWindowRgn(hwnd, region, true) == 0)
            DeleteObject(region);
    }

    private void OnFrameUpdated(CharacterFrame frame)
    {
        if (frame.State != _lastRenderedState)
        {
            if (frame.State == CharacterState.Rolling)
                ApplyRollingWindowRegion();
            else if (_lastRenderedState == CharacterState.Rolling)
                ApplyDogWindowRegion(frame.FacingDirection);

            _lastRenderedState = frame.State;
        }

        if (frame.State != CharacterState.Rolling &&
            Math.Abs(frame.FacingDirection - _lastFacingDirection) > 0.001)
        {
            ApplyDogWindowRegion(frame.FacingDirection);
        }

        if (frame.State != CharacterState.Rolling)
            _lastFacingDirection = frame.FacingDirection;

        Dog.SetFrame(frame);

        if (Math.Abs(frame.HorizontalDelta) < 0.01 || !IsVisible)
            return;

        var workArea = SystemParameters.WorkArea;
        var nextLeft = Left + frame.HorizontalDelta;
        var rightLimit = workArea.Right - Width;
        if (nextLeft < workArea.Left || nextLeft > rightLimit)
        {
            _engine.ReverseDirection();
            nextLeft = Math.Clamp(nextLeft, workArea.Left, rightLimit);
        }

        Left = nextLeft;
    }

    private void Dog_MouseEnter(object sender, MouseEventArgs e)
    {
        _mouseIsInside = true;
        _engine.ReactToMouse();
    }

    private void Dog_MouseLeave(object sender, MouseEventArgs e)
    {
        _mouseIsInside = false;
        _engine.PointerLeft();
    }

    private void Dog_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_mouseIsInside)
            return;

        var point = e.GetPosition(Dog);
        var normalized = (point.X / Math.Max(1, Dog.ActualWidth) - 0.5) * 2.0;
        _engine.TrackPointer(normalized);
    }

    private void Dog_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _engine.Pet();
        e.Handled = true;
    }

    private void HideTemporarily()
    {
        _showAgainTimer.Stop();
        Hide();
        _showAgainTimer.Start();
    }

    private void ShowDog()
    {
        _showAgainTimer.Stop();
        Show();
        Activate();
    }

    private void SetStartup(bool enabled)
    {
        _settings.StartWithWindows = enabled;
        SettingsStore.Save(_settings);

        const string runKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        using var runKey = Registry.CurrentUser.OpenSubKey(runKeyPath, writable: true)
            ?? Registry.CurrentUser.CreateSubKey(runKeyPath, writable: true);

        if (runKey is null)
            return;

        const string valueName = "Hompike";
        if (enabled)
        {
            var executable = Environment.ProcessPath;
            if (!string.IsNullOrWhiteSpace(executable))
            {
                var quote = (char)34;
                runKey.SetValue(valueName, quote + executable + quote + " --background");
            }
        }
        else
        {
            runKey.DeleteValue(valueName, throwOnMissingValue: false);
        }
    }

    private void ExitApplication()
    {
        _allowExit = true;
        _showAgainTimer.Stop();
        _engine.Dispose();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        Close();
        System.Windows.Application.Current.Shutdown();
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_allowExit)
            return;

        e.Cancel = true;
        Hide();
    }

    protected override void OnClosed(EventArgs e)
    {
        _engine.Dispose();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        base.OnClosed(e);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;

        public NativePoint(int x, int y)
        {
            X = x;
            Y = y;
        }
    }

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern IntPtr CreatePolygonRgn(
        [In] NativePoint[] points, int pointCount, int fillMode);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern IntPtr CreateEllipticRgn(int left, int top, int right, int bottom);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool redraw);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);
}
