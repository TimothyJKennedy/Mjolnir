using Mjolnir.Native;

namespace Mjolnir.Windowing;

internal static class WindowCenterer
{
    private const int CascadeOffset = 32;

    internal static void CenterWindowsOnMonitor(IReadOnlyList<nint> windows, POINT clickPoint)
    {
        var workArea = MonitorHelper.GetWorkAreaForPoint(clickPoint);
        if (workArea.Width <= 0 || workArea.Height <= 0)
        {
            return;
        }

        for (var index = 0; index < windows.Count; index++)
        {
            CenterSingleWindow(windows[index], workArea, index);
        }
    }

    private static void CenterSingleWindow(nint hwnd, RECT workArea, int cascadeIndex)
    {
        if (User32.IsIconic(hwnd))
        {
            User32.ShowWindow(hwnd, ShowWindowCommand.Restore);
        }

        if (User32.IsZoomed(hwnd))
        {
            User32.ShowWindow(hwnd, ShowWindowCommand.Restore);
        }

        if (!User32.GetWindowRect(hwnd, out var windowRect))
        {
            return;
        }

        var width = Math.Min(windowRect.Width, workArea.Width);
        var height = Math.Min(windowRect.Height, workArea.Height);

        var x = workArea.Left + (workArea.Width - width) / 2 + cascadeIndex * CascadeOffset;
        var y = workArea.Top + (workArea.Height - height) / 2 + cascadeIndex * CascadeOffset;

        x = Math.Max(workArea.Left, Math.Min(x, workArea.Right - width));
        y = Math.Max(workArea.Top, Math.Min(y, workArea.Bottom - height));

        var flags = SetWindowPosFlags.NoZOrder;
        if (width != windowRect.Width || height != windowRect.Height)
        {
            flags = SetWindowPosFlags.NoZOrder;
            User32.SetWindowPos(hwnd, User32.HwndTop, x, y, width, height, flags);
            return;
        }

        User32.SetWindowPos(
            hwnd,
            User32.HwndTop,
            x,
            y,
            0,
            0,
            flags | SetWindowPosFlags.NoSize);
    }
}
