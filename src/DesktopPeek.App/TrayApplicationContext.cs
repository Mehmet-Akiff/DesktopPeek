using System.Diagnostics;
using System.Drawing.Drawing2D;
using DesktopPeek.Core;

namespace DesktopPeek.App;

/// <summary>
/// Hidden message-window host + system tray UI for DesktopPeek.
/// Uses Ctrl+Shift tap as the sole global toggle trigger (no mouse hooks).
/// </summary>
public sealed class TrayApplicationContext : ApplicationContext
{
    private sealed class MessageWindow : Form
    {
        public MessageWindow()
        {
            ShowInTaskbar = false;
            WindowState = FormWindowState.Minimized;
            FormBorderStyle = FormBorderStyle.None;
            Opacity = 0;
            Size = new Size(1, 1);
            // Force handle creation immediately without showing a visible window.
            _ = Handle;
        }

        protected override void SetVisibleCore(bool value)
        {
            base.SetVisibleCore(false);
        }
    }

    private readonly string _configPath;
    private readonly AppConfig _config;
    private readonly Win32DesktopSurface _surface;
    private readonly DesktopVisibilityController _controller;
    private readonly MessageWindow _messageWindow;
    private readonly DesktopKeyboardHook _keyboardHook;
    private readonly NotifyIcon _trayIcon;
    private readonly System.Windows.Forms.Timer _idleTimer;

    private ToolStripMenuItem _toggleItem = null!;
    private ToolStripMenuItem _startupItem = null!;
    private readonly Dictionary<int, ToolStripMenuItem> _autoHideItems = new();

    public TrayApplicationContext()
    {
        _configPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "DesktopPeek",
            "config.json");

        _config = AppConfig.LoadOrDefault(_configPath);
        _config.ShowOnDesktopRightClick = false;
        _config.ToggleOnMiddleClick = false;
        _config.ToggleOnDoubleClick = false;
        _config.Hotkey = "Ctrl+Shift";

        _surface = new Win32DesktopSurface();
        _controller = new DesktopVisibilityController(_surface, _config);

        _messageWindow = new MessageWindow();

        _keyboardHook = new DesktopKeyboardHook(
            _messageWindow,
            onCtrlShiftTap: () => _controller.OnHotkeyPressed());
        _keyboardHook.Install();

        _trayIcon = new NotifyIcon
        {
            Icon = CreateTrayIcon(iconsVisible: !_config.StartHidden),
            Text = "DesktopPeek (Ctrl+Shift)",
            Visible = true,
            ContextMenuStrip = BuildContextMenu()
        };
        _trayIcon.DoubleClick += (_, _) => _controller.OnHotkeyPressed();

        _controller.VisibilityChanged += OnVisibilityChanged;

        _idleTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        _idleTimer.Tick += (_, _) =>
        {
            if (!_keyboardHook.IsInstalled)
            {
                _keyboardHook.Install();
            }

            if (!_controller.AreIconsVisible && _surface.IsIconsCurrentlyVisible())
            {
                _surface.SetIconsVisible(false);
            }

            _controller.OnIdleTick(Win32DesktopSurface.GetLastInputElapsed());
        };
        _idleTimer.Start();

        Win32DesktopSurface.SetTaskbarAutoHide(true);
        SyncStartupIfNeeded();
        _controller.Initialize();
    }

    private ContextMenuStrip BuildContextMenu()
    {
        var menu = new ContextMenuStrip();

        _toggleItem = new ToolStripMenuItem("Simgeleri Göster (Ctrl+Shift)", null, (_, _) => _controller.OnHotkeyPressed());
        menu.Items.Add(_toggleItem);
        menu.Items.Add(new ToolStripSeparator());

        var autoHideMenu = new ToolStripMenuItem("Ekran Koruyucu (Otomatik Gizle)");
        AddAutoHideOption(autoHideMenu, "Kapalı", 0);
        AddAutoHideOption(autoHideMenu, "10 saniye", 10);
        AddAutoHideOption(autoHideMenu, "15 saniye", 15);
        AddAutoHideOption(autoHideMenu, "30 saniye", 30);
        AddAutoHideOption(autoHideMenu, "60 saniye", 60);
        menu.Items.Add(autoHideMenu);

        _startupItem = new ToolStripMenuItem("Windows Başlangıcında Çalıştır", null, (_, _) =>
        {
            _config.LaunchAtStartup = !_config.LaunchAtStartup;
            _startupItem.Checked = _config.LaunchAtStartup;
            StartupManager.SetEnabled(_config.LaunchAtStartup, Application.ExecutablePath);
            _config.Save(_configPath);
        })
        { Checked = _config.LaunchAtStartup };
        menu.Items.Add(_startupItem);

        menu.Items.Add(new ToolStripSeparator());

        var livelyItem = new ToolStripMenuItem("Lively Wallpaper'ı Aç", null, (_, _) => LaunchLivelyWallpaper());
        menu.Items.Add(livelyItem);

        var exitItem = new ToolStripMenuItem("Çıkış (Simgeleri Geri Getir)", null, (_, _) => ExitThread());
        menu.Items.Add(exitItem);

        RefreshAutoHideChecks();
        return menu;
    }

    private void AddAutoHideOption(ToolStripMenuItem parent, string label, int seconds)
    {
        var item = new ToolStripMenuItem(label, null, (_, _) =>
        {
            if (seconds == 0)
            {
                _config.AutoHideEnabled = false;
            }
            else
            {
                _config.AutoHideEnabled = true;
                _config.AutoHideSeconds = seconds;
            }
            _config.Save(_configPath);
            RefreshAutoHideChecks();
        });
        _autoHideItems[seconds] = item;
        parent.DropDownItems.Add(item);
    }

    private void RefreshAutoHideChecks()
    {
        int activeKey = _config.AutoHideEnabled ? _config.AutoHideSeconds : 0;
        foreach (var (sec, item) in _autoHideItems)
        {
            item.Checked = sec == activeKey;
        }
    }

    private void OnVisibilityChanged(bool visible)
    {
        _toggleItem.Text = visible
            ? "Simgeleri Gizle (Ctrl+Shift)"
            : "Simgeleri Göster (Ctrl+Shift)";

        var oldIcon = _trayIcon.Icon;
        _trayIcon.Icon = CreateTrayIcon(visible);
        oldIcon?.Dispose();
    }

    private void SyncStartupIfNeeded()
    {
        if (_config.LaunchAtStartup && !StartupManager.IsEnabled())
        {
            StartupManager.SetEnabled(true, Application.ExecutablePath);
        }
    }

    private static void LaunchLivelyWallpaper()
    {
        var candidates = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Lively Wallpaper", "Lively.exe"),
            @"C:\Program Files\Lively Wallpaper\Lively.exe",
            @"C:\Program Files (x86)\Lively Wallpaper\Lively.exe"
        };

        foreach (var path in candidates)
        {
            if (File.Exists(path))
            {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
                return;
            }
        }

        Process.Start(new ProcessStartInfo("explorer.exe", @"shell:AppsFolder\12030rocksdanister.LivelyWallpaper_97hta09mmv6hy!App")
        {
            UseShellExecute = true
        });
    }

    private static Icon CreateTrayIcon(bool iconsVisible)
    {
        using var bmp = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        var bgColor = iconsVisible ? Color.FromArgb(34, 197, 94) : Color.FromArgb(59, 130, 246);
        using var bgBrush = new SolidBrush(bgColor);
        g.FillEllipse(bgBrush, 2, 2, 28, 28);

        using var pen = new Pen(Color.White, 2.2f);
        g.DrawRectangle(pen, 8, 9, 16, 11);
        g.DrawLine(pen, 13, 23, 19, 23);
        g.DrawLine(pen, 16, 20, 16, 23);

        if (iconsVisible)
        {
            using var dotBrush = new SolidBrush(Color.White);
            g.FillRectangle(dotBrush, 11, 12, 3, 3);
            g.FillRectangle(dotBrush, 16, 12, 3, 3);
        }

        return Icon.FromHandle(bmp.GetHicon());
    }

    protected override void ExitThreadCore()
    {
        _idleTimer.Stop();
        _idleTimer.Dispose();
        _keyboardHook.Dispose();
        _controller.OnAppExit();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _messageWindow.Dispose();
        base.ExitThreadCore();
    }
}
