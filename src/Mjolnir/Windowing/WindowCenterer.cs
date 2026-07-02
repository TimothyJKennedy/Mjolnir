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
            var bringToFront = index == 0;
            CenterSingleWindow(windows[index], workArea, index, bringToFront);
        }
    }

    private static void CenterSingleWindow(nint hwnd, RECT workArea, int cascadeIndex, bool bringToFront)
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

        var insertAfter = bringToFront ? User32.HwndTop : User32.HwndTop;
        var flags = bringToFront
            ? SetWindowPosFlags.ShowWindow
            : SetWindowPosFlags.NoZOrder | SetWindowPosFlags.NoActivate;

        if (width != windowRect.Width || height != windowRect.Height)
        {
            User32.SetWindowPos(hwnd, insertAfter, x, y, width, height, flags);
            return;
        }

        User32.SetWindowPos(
            hwnd,
            insertAfter,
            x,
            y,
            0,
            0,
            flags | SetWindowPosFlags.NoSize);
    }
}
