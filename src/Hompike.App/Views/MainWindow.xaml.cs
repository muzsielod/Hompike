using System;
using System.Linq;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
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
                CharacterState.LickingMonitor => "Lick monitor",
                CharacterState.Tracking => "Scent tracking",
                CharacterState.Digging => "Digging",
                CharacterState.Stretching => "Stretching",
                CharacterState.ShakeOff => "Shake-off",
                CharacterState.EarScratch => "Ear scratching",
                CharacterState.Pee => "Pee (leg lift)",
                CharacterState.Poop => "Poop (squat)",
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

        UpdateGroundEffects(frame);
        FallbackDog.SetFrame(frame);
        _renderer.SetFrame(frame);
    }

    private void UpdateGroundEffects(CharacterFrame frame)
    {
        var isPee = frame.State == CharacterState.Pee;
        var isPoop = frame.State == CharacterState.Poop;
        PeeEffect.Visibility = isPee ? Visibility.Visible : Visibility.Collapsed;
        PoopEffect.Visibility = isPoop ? Visibility.Visible : Visibility.Collapsed;

        if (!isPee && !isPoop)
            return;

        // Effects sit just behind the hind paws. Mirror their placement when
        // Hompike turns around so they remain behind the dog, not under its nose.
        var left = frame.FacingDirection < 0 ? 192.0 : 68.0;
        var top = 139.0;
        var progress = Math.Clamp(frame.StateProgress, 0.0, 1.0);

        if (isPee)
        {
            Canvas.SetLeft(PeeEffect, left);
            Canvas.SetTop(PeeEffect, top);
            var growth = Math.Clamp((progress - 0.18) / 0.58, 0.0, 1.0);
            PeePuddle.Width = 5.0 + growth * 23.0;
            PeePuddle.Height = 3.0 + growth * 5.5;
            PeePuddle.Opacity = progress < 0.18 ? 0.15 : 0.92;
            PeeDropOne.Opacity = progress is > 0.22 and < 0.76
                ? 0.35 + 0.55 * Math.Abs(Math.Sin(progress * 31.0)) : 0.0;
            PeeDropTwo.Opacity = progress is > 0.35 and < 0.84
                ? 0.25 + 0.60 * Math.Abs(Math.Sin(progress * 27.0 + 1.2)) : 0.0;
            PeeEffect.Opacity = progress > 0.90
                ? Math.Clamp((1.0 - progress) / 0.10, 0.0, 1.0) : 1.0;
        }
        else
        {
            Canvas.SetLeft(PoopEffect, left + 2.0);
            Canvas.SetTop(PoopEffect, top - 1.0);
            var growth = Math.Clamp((progress - 0.38) / 0.28, 0.0, 1.0);
            PoopEffect.RenderTransform = new ScaleTransform(
                0.25 + growth * 0.75,
                0.25 + growth * 0.75);
            PoopEffect.Opacity = progress < 0.36 ? 0.0 :
                progress > 0.92 ? Math.Clamp((1.0 - progress) / 0.08, 0.0, 1.0) : 1.0;
        }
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
        var normalizedX = point.X / Math.Max(1, DogSurface.ActualWidth);
        var normalizedY = point.Y / Math.Max(1, DogSurface.ActualHeight);
        var horizontal = (normalizedX - 0.72) / 0.28;
        var vertical = (0.58 - normalizedY) / 0.42;
        _engine.TrackPointer(
            Math.Clamp(horizontal, -1.0, 1.0),
            Math.Clamp(vertical, -1.0, 1.0));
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
