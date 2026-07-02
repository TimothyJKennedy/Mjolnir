using Mjolnir.Native;

namespace Mjolnir.Windowing;

internal static class WindowActivationHelper
{
    internal static void ActivateWindow(nint hwnd)
    {
        if (hwnd == 0)
        {
            return;
        }

        User32.GetWindowThreadProcessId(hwnd, out var processId);
        if (processId != 0)
        {
            User32.AllowSetForegroundWindow(processId);
        }

        User32.AllowSetForegroundWindow(User32.AsfwAny);

        if (User32.IsIconic(hwnd))
        {
            User32.ShowWindow(hwnd, ShowWindowCommand.Restore);
        }

        User32.ShowWindow(hwnd, ShowWindowCommand.Show);
        TaskbarList.ActivateTab(hwnd);
        User32.SwitchToThisWindow(hwnd, true);
        User32.BringWindowToTop(hwnd);
        TrySetForegroundWindow(hwnd);
        RaiseToFront(hwnd);
        TrySetForegroundWindow(hwnd);
        WindowFlashHelper.StopFlashing(hwnd);
    }

    internal static void ActivateWindows(IEnumerable<nint> windows)
    {
        var list = windows.Where(hwnd => hwnd != 0).Distinct().ToList();
        if (list.Count == 0)
        {
            return;
        }

        foreach (var hwnd in list)
        {
            WindowFlashHelper.StopFlashing(hwnd);
        }

        ActivateWindow(list[0]);
    }

    private static void TrySetForegroundWindow(nint hwnd)
    {
        var foreground = User32.GetForegroundWindow();
        if (foreground == hwnd)
        {
            return;
        }

        var foregroundThread = User32.GetWindowThreadProcessId(foreground, out _);
        var targetThread = User32.GetWindowThreadProcessId(hwnd, out _);

        var attached = false;
        if (foregroundThread != 0 && targetThread != 0 && foregroundThread != targetThread)
        {
            attached = User32.AttachThreadInput(foregroundThread, targetThread, true);
        }

        User32.SetForegroundWindow(hwnd);

        if (attached)
        {
            User32.AttachThreadInput(foregroundThread, targetThread, false);
        }
    }

    private static void RaiseToFront(nint hwnd)
    {
        User32.SetWindowPos(
            hwnd,
            User32.HwndTopMost,
            0,
            0,
            0,
            0,
            SetWindowPosFlags.NoMove | SetWindowPosFlags.NoSize | SetWindowPosFlags.ShowWindow);

        User32.SetWindowPos(
            hwnd,
            User32.HwndNotTopMost,
            0,
            0,
            0,
            0,
            SetWindowPosFlags.NoMove | SetWindowPosFlags.NoSize | SetWindowPosFlags.ShowWindow);
    }
}
