using Mjolnir.Hooks;
using Mjolnir.Settings;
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
    private SettingsForm? _settingsForm;

    public TrayApplicationContext()
    {
        _syncContext = SynchronizationContext.Current;

        ActivationSettingsProvider.SettingsChanged += UpdateTrayText;

        _startupMenuItem = new ToolStripMenuItem("Run at startup")
        {
            CheckOnClick = true,
            Checked = IsStartupEnabled()
        };
        _startupMenuItem.Click += (_, _) => ToggleStartup(_startupMenuItem.Checked);

        var menu = new ContextMenuStrip();
        menu.Items.Add("Settings...", null, (_, _) => OpenSettings());
        menu.Items.Add(_startupMenuItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());

        _notifyIcon = new NotifyIcon
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application,
            Text = GetTrayTooltip(),
            Visible = true,
            ContextMenuStrip = menu
        };
        _notifyIcon.DoubleClick += (_, _) => OpenSettings();

        _mouseHook = new LowLevelMouseHook(
            _syncContext ?? new WindowsFormsSynchronizationContext(),
            OnTaskbarCenterRequested);
        _mouseHook.Install();
    }

    private void OpenSettings()
    {
        if (_settingsForm is { IsDisposed: false })
        {
            _settingsForm.BringToFront();
            _settingsForm.Focus();
            return;
        }

        _settingsForm = new SettingsForm();
        _settingsForm.FormClosed += (_, _) => _settingsForm = null;
        _settingsForm.Show();
        _settingsForm.Activate();
    }

    private void UpdateTrayText()
    {
        if (_syncContext is not null)
        {
            _syncContext.Post(_ => _notifyIcon.Text = GetTrayTooltip(), null);
            return;
        }

        _notifyIcon.Text = GetTrayTooltip();
    }

    private static string GetTrayTooltip()
    {
        var text = "Mjolnir - " + ActivationSettingsProvider.Current.ToDisplayString();
        return text.Length <= 63 ? text : text[..63];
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
        ActivationSettingsProvider.SettingsChanged -= UpdateTrayText;
        _settingsForm?.Close();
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
