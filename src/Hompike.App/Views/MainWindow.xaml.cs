using System;
using System.Linq;
using System.Diagnostics;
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
    private readonly RiggedDachshundRenderer _renderer;
    private readonly AppSettings _settings;
    private readonly Forms.NotifyIcon _trayIcon;
    private readonly Forms.ToolStripMenuItem _pauseItem;
    private readonly Forms.ToolStripMenuItem _startupItem;
    private readonly DispatcherTimer _showAgainTimer = new();
    private bool _allowExit;
    private bool _mouseIsInside;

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

        if (_renderer.TryLoadModel(out var modelError))
        {
            FallbackDog.Visibility = Visibility.Collapsed;
            Debug.WriteLine("Hompike rigged model loaded successfully.");
        }
        else
        {
            Debug.WriteLine($"Hompike rigged model unavailable; using fallback renderer: {modelError}");
        }

        _engine.Start();

        if (Environment.GetCommandLineArgs().Contains("--background", StringComparer.OrdinalIgnoreCase))
            Hide();
    }

    private void OnFrameUpdated(CharacterFrame frame)
    {
        FallbackDog.SetFrame(frame);
        _renderer.SetFrame(frame);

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
