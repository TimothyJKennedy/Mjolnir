using System.Text;
using Mjolnir.Native;

namespace Mjolnir.Taskbar;

internal enum TaskbarRegion
{
    None,
    AppButtons,
    SystemTray
}

internal static class TaskbarHitTest
{
    private const string ShellTrayClass = "Shell_TrayWnd";
    private const string SecondaryTrayClass = "Shell_SecondaryTrayWnd";
    private const string TrayNotifyClass = "TrayNotifyWnd";
    private const string DesktopBridgeClass = "Windows.UI.Composition.DesktopWindowContentBridge";

    internal static bool IsTaskbarAppButtonClick(POINT point)
    {
        if (ClassifyByHwnd(point) == TaskbarRegion.AppButtons)
        {
            return true;
        }

        return IsPointInTaskbarButtonArea(point);
    }

    internal static IEnumerable<nint> EnumerateTrayWindows() => GetAllTrayWindows();

    internal static TaskbarRegion ClassifyByHwnd(POINT point)
    {
        var hwnd = User32.WindowFromPoint(point);
        if (hwnd == 0)
        {
            return TaskbarRegion.None;
        }

        if (IsInSystemTray(hwnd))
        {
            return TaskbarRegion.SystemTray;
        }

        for (var current = hwnd; current != 0; current = GetParent(current))
        {
            var className = GetClassName(current);
            if (className == TrayNotifyClass)
            {
                return TaskbarRegion.SystemTray;
            }

            if (className is ShellTrayClass or SecondaryTrayClass)
            {
                return TaskbarRegion.AppButtons;
            }

            if (className == DesktopBridgeClass)
            {
                var parent = GetParent(current);
                var parentClass = GetClassName(parent);
                if (parentClass is ShellTrayClass or SecondaryTrayClass && !IsInSystemTray(current))
                {
                    return TaskbarRegion.AppButtons;
                }
            }
        }

        return TaskbarRegion.None;
    }

    private static bool IsPointInTaskbarButtonArea(POINT point)
    {
        foreach (var tray in GetAllTrayWindows())
        {
            if (!User32.GetWindowRect(tray, out var trayRect) || !ContainsPoint(trayRect, point))
            {
                continue;
            }

            var notify = User32.FindWindowEx(tray, 0, TrayNotifyClass, null);
            if (notify != 0
                && User32.GetWindowRect(notify, out var notifyRect)
                && ContainsPoint(notifyRect, point))
            {
                return false;
            }

            return true;
        }

        return false;
    }

    private static IEnumerable<nint> GetAllTrayWindows()
    {
        var primary = User32.FindWindow(ShellTrayClass, null);
        if (primary != 0)
        {
            yield return primary;
        }

        nint current = 0;
        while (true)
        {
            current = User32.FindWindowEx(0, current, SecondaryTrayClass, null);
            if (current == 0)
            {
                yield break;
            }

            yield return current;
        }
    }

    private static bool ContainsPoint(RECT rect, POINT point)
    {
        return point.X >= rect.Left
               && point.X < rect.Right
               && point.Y >= rect.Top
               && point.Y < rect.Bottom;
    }

    private static bool IsInSystemTray(nint hwnd)
    {
        foreach (var tray in GetAllTrayWindows())
        {
            var notify = User32.FindWindowEx(tray, 0, TrayNotifyClass, null);
            if (notify != 0 && (hwnd == notify || User32.IsChild(notify, hwnd)))
            {
                return true;
            }
        }

        return false;
    }

    private static nint GetParent(nint hwnd)
    {
        const uint gaParent = 1;
        return User32.GetAncestor(hwnd, gaParent);
    }

    private static string GetClassName(nint hwnd)
    {
        var builder = new StringBuilder(256);
        _ = User32.GetClassName(hwnd, builder, builder.Capacity);
        return builder.ToString();
    }
}
