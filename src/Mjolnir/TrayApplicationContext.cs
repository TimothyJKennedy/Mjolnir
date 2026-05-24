using Mjolnir.Hooks;
using Microsoft.Win32;

namespace Mjolnir;

internal sealed class TrayApplicationContext : ApplicationContext
{
    private const string StartupRegistryKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string StartupValueName = "Mjolnir";

    private readonly NotifyIcon _notifyIcon;
    private readonly LowLevelMouseHook _mouseHook;
    private readonly ToolStripMenuItem _startupMenuItem;
    private readonly SynchronizationContext? _syncContext;

    public TrayApplicationContext()
    {
        _syncContext = SynchronizationContext.Current;
        _mouseHook = new LowLevelMouseHook(OnTaskbarCenterRequested);
        _mouseHook.Start();

        _startupMenuItem = new ToolStripMenuItem("Run at startup")
        {
            CheckOnClick = true,
            Checked = IsStartupEnabled()
        };
        _startupMenuItem.Click += (_, _) => ToggleStartup(_startupMenuItem.Checked);

        var menu = new ContextMenuStrip();
        menu.Items.Add(_startupMenuItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());

        _notifyIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "Mjolnir - Alt+C+Click taskbar to center",
            Visible = true,
            ContextMenuStrip = menu
        };
        _notifyIcon.DoubleClick += (_, _) => ShowBalloon("Hold Alt+C and left-click a taskbar app button to center its window(s) on that monitor.");
    }

    private void OnTaskbarCenterRequested(string message)
    {
        if (_syncContext is not null)
        {
            _syncContext.Post(_ => ShowBalloon(message), null);
            return;
        }

        ShowBalloon(message);
    }

    protected override void ExitThreadCore()
    {
        _mouseHook.Dispose();
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        base.ExitThreadCore();
    }

    private void ShowBalloon(string text)
    {
        _notifyIcon.BalloonTipTitle = "Mjolnir";
        _notifyIcon.BalloonTipText = text;
        _notifyIcon.ShowBalloonTip(3000);
    }

    private static bool IsStartupEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(StartupRegistryKey, writable: false);
        var value = key?.GetValue(StartupValueName) as string;
        var exePath = Application.ExecutablePath;
        return string.Equals(value, exePath, StringComparison.OrdinalIgnoreCase);
    }

    private static void ToggleStartup(bool enable)
    {
        using var key = Registry.CurrentUser.OpenSubKey(StartupRegistryKey, writable: true)
                        ?? Registry.CurrentUser.CreateSubKey(StartupRegistryKey, writable: true);

        if (enable)
        {
            key.SetValue(StartupValueName, Application.ExecutablePath);
        }
        else
        {
            key.DeleteValue(StartupValueName, throwOnMissingValue: false);
        }
    }
}
