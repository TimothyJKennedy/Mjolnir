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

        User32.AllowSetForegroundWindow(User32.AsfwAny);
        User32.SwitchToThisWindow(hwnd, true);
        User32.BringWindowToTop(hwnd);
        User32.SetForegroundWindow(hwnd);
        TaskbarList.ActivateTab(hwnd);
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
}
