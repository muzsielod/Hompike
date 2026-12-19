using System;
using System.Linq;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using MouseButtonEventArgs = System.Windows.Input.MouseButtonEventArgs;
using System.Windows.Threading;
using System.Windows.Media;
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
    private readonly RiggedDachshundRenderer _renderer;
    private readonly AppSettings _settings;
    private readonly Forms.NotifyIcon _trayIcon;
    private readonly Forms.ToolStripMenuItem _pauseItem;
    private readonly Forms.ToolStripMenuItem _startupItem;
    private readonly DispatcherTimer _showAgainTimer = new();
    private bool _allowExit;
    private bool _mouseIsInside;
    private readonly System.Collections.Generic.List<Point> _roamingWaypoints = new();
    private int _roamingWaypointIndex;

    public MainWindow()
    {
        InitializeComponent();
        _renderer = new RiggedDachshundRenderer(RiggedViewport);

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
            var label = state switch
            {
                CharacterState.MouseReaction => "Mouse reaction",
                CharacterState.Grooming => "Grooming / licking",
                CharacterState.Tracking => "Scent tracking",
                CharacterState.Digging => "Digging",
                CharacterState.Stretching => "Stretching",
                CharacterState.ShakeOff => "Shake-off",
                CharacterState.EarScratch => "Ear scratching",
                _ => state.ToString()
            };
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
        RebuildRoamingRoute();
        if (_roamingWaypoints.Count > 0)
        {
            Left = _roamingWaypoints[0].X;
            Top = _roamingWaypoints[0].Y;
            _roamingWaypointIndex = 1 % _roamingWaypoints.Count;
        }
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

        if (_renderer.TryLoadModel(out var modelError))
        {
            FallbackDog.Visibility = Visibility.Collapsed;
            _trayIcon.Text = "Hompike - rigged 3D model";
            Debug.WriteLine("Hompike rigged model loaded successfully.");
        }
        else
        {
            _trayIcon.Text = "Hompike - fallback model";
            Debug.WriteLine($"Hompike rigged model unavailable; using fallback renderer: {modelError}");
        }

        _engine.PreviewState(CharacterState.Walking);
        _engine.Start();

        if (Environment.GetCommandLineArgs().Contains("--background", StringComparer.OrdinalIgnoreCase))
            Hide();
    }

    private void OnFrameUpdated(CharacterFrame frame)
    {
        if (Math.Abs(frame.HorizontalDelta) > 0.001 && IsVisible && _roamingWaypoints.Count > 0)
        {
            var target = _roamingWaypoints[_roamingWaypointIndex];
            var dx = target.X - Left;
            var dy = target.Y - Top;
            var distance = Math.Sqrt(dx * dx + dy * dy);
            var step = Math.Abs(frame.HorizontalDelta);
            if (distance <= Math.Max(step, 2.0))
            {
                Left = target.X;
                Top = target.Y;
                _roamingWaypointIndex = (_roamingWaypointIndex + 1) % _roamingWaypoints.Count;
            }
            else if (distance > 0.001)
            {
                Left += dx / distance * step;
                Top += dy / distance * step;
            }

            var facing = Math.Abs(dx) > 1.0 ? Math.Sign(dx) : frame.FacingDirection;
            frame = frame with { FacingDirection = facing };
        }

        FallbackDog.SetFrame(frame);
        _renderer.SetFrame(frame);
    }

    private void RebuildRoamingRoute()
    {
        _roamingWaypoints.Clear();
        var dpi = VisualTreeHelper.GetDpi(this);
        var scaleX = Math.Max(0.1, dpi.DpiScaleX);
        var scaleY = Math.Max(0.1, dpi.DpiScaleY);
        var screens = Forms.Screen.AllScreens
            .Select(screen => new
            {
                screen.DeviceName,
                Area = screen.WorkingArea,
                Left = screen.WorkingArea.Left / scaleX,
                Top = screen.WorkingArea.Top / scaleY,
                Right = screen.WorkingArea.Right / scaleX,
                Bottom = screen.WorkingArea.Bottom / scaleY
            })
            .ToList();

        if (screens.Count == 0)
            return;

        var primary = screens.FirstOrDefault(s => Forms.Screen.AllScreens
            .First(screen => screen.DeviceName == s.DeviceName).Primary) ?? screens[0];

        Point EdgePoint(dynamic screen, int edge)
        {
            var left = (double)screen.Left;
            var top = (double)screen.Top;
            var right = (double)screen.Right - Width;
            var bottom = (double)screen.Bottom - Height;
            var lowerY = Math.Max(top, bottom - 10.0);
            var centerX = left + Math.Max(0, right - left) / 2.0;
            return edge switch
            {
                0 => new Point(left + 8, lowerY),
                1 => new Point(right - 8, lowerY),
                2 => new Point(centerX, top + 8),
                _ => new Point(centerX, bottom - 8)
            };
        }

        var ordered = new System.Collections.Generic.List<dynamic> { primary };
        var remaining = screens.Where(s => s.DeviceName != primary.DeviceName).ToList();
        var current = EdgePoint(primary, 0);
        _roamingWaypoints.Add(current);
        _roamingWaypoints.Add(EdgePoint(primary, 1));
        current = _roamingWaypoints[^1];

        while (remaining.Count > 0)
        {
            var next = remaining
                .OrderBy(s =>
                {
                    var cx = (s.Left + s.Right - Width) / 2.0;
                    var cy = (s.Top + s.Bottom - Height) / 2.0;
                    var x = cx - current.X;
                    var y = cy - current.Y;
                    return x * x + y * y;
                })
                .First();

            remaining.Remove(next);
            var edges = Enumerable.Range(0, 4)
                .Select(edge => EdgePoint(next, edge))
                .ToArray();
            var entry = edges.OrderBy(p =>
            {
                var x = p.X - current.X;
                var y = p.Y - current.Y;
                return x * x + y * y;
            }).First();
            var entryIndex = Array.IndexOf(edges, entry);
            var exit = EdgePoint(next, entryIndex switch
            {
                0 => 1,
                1 => 0,
                2 => 3,
                _ => 2
            });
            _roamingWaypoints.Add(entry);
            _roamingWaypoints.Add(exit);
            current = exit;
        }

        _roamingWaypoints.Add(EdgePoint(primary, 0));
        _roamingWaypointIndex = _roamingWaypoints.Count > 1 ? 1 : 0;
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            var oldIndex = _roamingWaypointIndex;
            RebuildRoamingRoute();
            if (_roamingWaypoints.Count > 0)
                _roamingWaypointIndex = Math.Min(oldIndex, _roamingWaypoints.Count - 1);
        }));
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

        var point = e.GetPosition(DogSurface);
        var normalized = (point.X / Math.Max(1, DogSurface.ActualWidth) - 0.5) * 2.0;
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
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        _engine.Dispose();
        _renderer.Dispose();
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
        _renderer.Dispose();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        base.OnClosed(e);
    }
}
