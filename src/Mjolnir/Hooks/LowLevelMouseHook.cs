using System.Runtime.InteropServices;
using Mjolnir.Interop;
using Mjolnir.Native;
using Mjolnir.Settings;
using Mjolnir.Taskbar;
using Mjolnir.Windowing;

namespace Mjolnir.Hooks;

internal sealed class LowLevelMouseHook : IDisposable
{
    private readonly SynchronizationContext _syncContext;
    private readonly Action<string> _notifyFailure;
    private readonly User32.LowLevelMouseProc _hookProc;
    private readonly object _flashLock = new();
    private nint _hookHandle;
    private bool _disposed;
    private UiAutomationSession? _uiAutomation;
    private List<nint> _lastCenteredWindows = [];

    public LowLevelMouseHook(SynchronizationContext syncContext, Action<string> notifyFailure)
    {
        _syncContext = syncContext;
        _notifyFailure = notifyFailure;
        _hookProc = HookCallback;
    }

    public void Install()
    {
        var moduleHandle = ResolveHookModuleHandle();
        _hookHandle = User32.SetWindowsHookEx(
            User32.WhMouseLl,
            _hookProc,
            moduleHandle,
            0);

        if (_hookHandle == 0)
        {
            var error = Marshal.GetLastWin32Error();
            _notifyFailure(
                $"Failed to install mouse hook (error {error}). " +
                "Restart Mjolnir. If it keeps happening, check whether security software is blocking input hooks.");
        }
    }

    private static nint ResolveHookModuleHandle()
    {
        // Single-file apps load managed code from memory; GetHINSTANCE returns -1.
        // The hook proc lives in the main executable, so use its module handle.
        return Kernel32.GetModuleHandle(null);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        if (_hookHandle != 0)
        {
            User32.UnhookWindowsHookEx(_hookHandle);
            _hookHandle = 0;
        }

        _uiAutomation?.Dispose();
        _uiAutomation = null;
    }

    private nint HookCallback(int nCode, nint wParam, nint lParam)
    {
        if (nCode >= 0 && wParam == User32.WmLButtonDown)
        {
            var hookStruct = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
            TryDismissAttentionOnClick(hookStruct.Pt);

            if (ChordState.IsActivationHeld() && TaskbarHitTest.IsTaskbarAppButtonClick(hookStruct.Pt))
            {
                var clickPoint = hookStruct.Pt;
                _syncContext.Post(_ => ProcessTaskbarCenter(clickPoint), null);
                return User32.HookHandled;
            }
        }

        return User32.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }

    private void TryDismissAttentionOnClick(POINT clickPoint)
    {
        List<nint> windows;
        lock (_flashLock)
        {
            if (_lastCenteredWindows.Count == 0)
            {
                return;
            }

            windows = _lastCenteredWindows.ToList();
        }

        if (!IsClickOnCenteredWindows(clickPoint, windows))
        {
            return;
        }

        var target = ResolveClickedWindow(clickPoint, windows);
        WindowActivationHelper.ActivateWindow(target);

        lock (_flashLock)
        {
            _lastCenteredWindows = [];
        }
    }

    private static nint ResolveClickedWindow(POINT clickPoint, List<nint> windows)
    {
        var hwndAtPoint = User32.WindowFromPoint(clickPoint);
        if (hwndAtPoint == 0)
        {
            return windows[0];
        }

        var rootWindow = User32.GetAncestor(hwndAtPoint, User32.GaRoot);
        if (rootWindow != 0 && windows.Contains(rootWindow))
        {
            return rootWindow;
        }

        foreach (var hwnd in windows)
        {
            if (User32.IsChild(hwnd, hwndAtPoint))
            {
                return hwnd;
            }
        }

        User32.GetWindowThreadProcessId(windows[0], out var trackedProcessId);
        User32.GetWindowThreadProcessId(rootWindow != 0 ? rootWindow : hwndAtPoint, out var clickedProcessId);
        if (trackedProcessId != 0 && trackedProcessId == clickedProcessId)
        {
            return rootWindow != 0 ? rootWindow : windows[0];
        }

        return windows[0];
    }

    private static bool IsClickOnCenteredWindows(POINT clickPoint, List<nint> windows)
    {
        var hwndAtPoint = User32.WindowFromPoint(clickPoint);
        if (hwndAtPoint == 0)
        {
            return false;
        }

        var rootWindow = User32.GetAncestor(hwndAtPoint, User32.GaRoot);
        if (rootWindow != 0 && windows.Contains(rootWindow))
        {
            return true;
        }

        foreach (var hwnd in windows)
        {
            if (hwndAtPoint == hwnd || User32.IsChild(hwnd, hwndAtPoint))
            {
                return true;
            }
        }

        if (rootWindow == 0)
        {
            return false;
        }

        User32.GetWindowThreadProcessId(windows[0], out var trackedProcessId);
        User32.GetWindowThreadProcessId(rootWindow, out var clickedProcessId);
        return trackedProcessId != 0 && trackedProcessId == clickedProcessId;
    }

    private UiAutomationSession GetOrCreateUiAutomation()
    {
        _uiAutomation ??= new UiAutomationSession();
        return _uiAutomation;
    }

    private void ProcessTaskbarCenter(POINT clickPoint)
    {
        try
        {
            var automation = GetOrCreateUiAutomation();
            var button = TaskbarButtonResolver.Resolve(clickPoint, automation);
            if (button is null)
            {
                _notifyFailure("Could not identify the taskbar button under the cursor.");
                return;
            }

            var windows = TaskbarGroupResolver.ResolveWindows(button);
            if (windows.Count == 0)
            {
                var label = string.IsNullOrWhiteSpace(button.Name) ? button.RawName : button.Name;
                _notifyFailure($"No running window found for \"{label}\".");
                return;
            }

            WindowCenterer.CenterWindowsOnMonitor(windows, clickPoint);
            WindowActivationHelper.ActivateWindows(windows);

            lock (_flashLock)
            {
                _lastCenteredWindows = windows.ToList();
            }
        }
        catch (Exception ex)
        {
            _notifyFailure($"Failed to center window: {ex.Message}");
        }
    }
}
