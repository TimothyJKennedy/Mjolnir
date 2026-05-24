using System.Runtime.InteropServices;
using Mjolnir.Native;
using Mjolnir.Taskbar;
using Mjolnir.Windowing;

namespace Mjolnir.Hooks;

internal sealed class LowLevelMouseHook : IDisposable
{
    private readonly Action<string> _notifyFailure;
    private readonly User32.LowLevelMouseProc _hookProc;
    private Thread? _hookThread;
    private uint _hookThreadId;
    private nint _hookHandle;
    private bool _disposed;

    public LowLevelMouseHook(Action<string> notifyFailure)
    {
        _notifyFailure = notifyFailure;
        _hookProc = HookCallback;
    }

    public void Start()
    {
        _hookThread = new Thread(HookThreadMain)
        {
            IsBackground = true,
            Name = "Mjolnir.MouseHook"
        };
        _hookThread.SetApartmentState(ApartmentState.STA);
        _hookThread.Start();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        if (_hookThreadId != 0)
        {
            User32.PostThreadMessage(_hookThreadId, User32.WmQuit, 0, 0);
            _hookThread?.Join(TimeSpan.FromSeconds(2));
        }
    }

    private void HookThreadMain()
    {
        _hookThreadId = (uint)Environment.CurrentManagedThreadId;
        _hookHandle = User32.SetWindowsHookEx(
            User32.WhMouseLl,
            _hookProc,
            Marshal.GetHINSTANCE(typeof(LowLevelMouseHook).Module),
            0);

        if (_hookHandle == 0)
        {
            _notifyFailure("Failed to install mouse hook.");
            return;
        }

        while (User32.GetMessage(out MSG msg, 0, 0, 0) > 0)
        {
            User32.TranslateMessage(ref msg);
            User32.DispatchMessage(ref msg);
        }

        User32.UnhookWindowsHookEx(_hookHandle);
        _hookHandle = 0;
    }

    private nint HookCallback(int nCode, nint wParam, nint lParam)
    {
        if (nCode >= 0 && wParam == User32.WmLButtonDown && ChordState.IsAltCHeld())
        {
            var hookStruct = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
            if (TryHandleTaskbarCenter(hookStruct.Pt))
            {
                return 1;
            }
        }

        return User32.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }

    private bool TryHandleTaskbarCenter(POINT clickPoint)
    {
        if (!TaskbarHitTest.IsTaskbarAppButtonClick(clickPoint))
        {
            return false;
        }

        try
        {
            var button = TaskbarButtonResolver.Resolve(clickPoint);
            if (button is null)
            {
                _notifyFailure("Could not identify the taskbar button under the cursor.");
                return true;
            }

            var windows = TaskbarGroupResolver.ResolveWindows(button);
            if (windows.Count == 0)
            {
                _notifyFailure("No running window found for that taskbar button.");
                return true;
            }

            WindowCenterer.CenterWindowsOnMonitor(windows, clickPoint);

            var foreground = windows[0];
            User32.SetForegroundWindow(foreground);
            return true;
        }
        catch (Exception ex)
        {
            _notifyFailure($"Failed to center window: {ex.Message}");
            return true;
        }
    }
}
