using System.Runtime.InteropServices;
using System.Text;
using Mjolnir.Native;

namespace Mjolnir.Taskbar;

internal static class TaskbarGroupResolver
{
    internal static List<nint> ResolveWindows(TaskbarButtonInfo button)
    {
        if (button.NativeWindowHandle != 0 && User32.IsWindowVisible(button.NativeWindowHandle))
        {
            var appId = GetAppUserModelId(button.NativeWindowHandle);
            if (!string.IsNullOrEmpty(appId))
            {
                var byAppId = FindWindowsByAppUserModelId(appId);
                if (byAppId.Count > 0)
                {
                    return byAppId;
                }
            }
        }

        var titleMatches = FindWindowsByTitle(button.Name);
        if (titleMatches.Count > 0)
        {
            var seed = titleMatches[0];
            var appId = GetAppUserModelId(seed);
            if (!string.IsNullOrEmpty(appId))
            {
                var grouped = FindWindowsByAppUserModelId(appId);
                if (grouped.Count > 0)
                {
                    return grouped;
                }
            }

            return titleMatches;
        }

        return [];
    }

    private static List<nint> FindWindowsByAppUserModelId(string appUserModelId)
    {
        var results = new List<nint>();
        User32.EnumWindows((hwnd, _) =>
        {
            if (!IsCandidateWindow(hwnd))
            {
                return true;
            }

            var currentAppId = GetAppUserModelId(hwnd);
            if (string.Equals(currentAppId, appUserModelId, StringComparison.OrdinalIgnoreCase))
            {
                results.Add(hwnd);
            }

            return true;
        }, 0);

        return OrderWindows(results);
    }

    private static List<nint> FindWindowsByTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return [];
        }

        var results = new List<nint>();
        User32.EnumWindows((hwnd, _) =>
        {
            if (!IsCandidateWindow(hwnd))
            {
                return true;
            }

            var windowTitle = GetWindowTitle(hwnd);
            if (TitleMatches(windowTitle, title))
            {
                results.Add(hwnd);
            }

            return true;
        }, 0);

        if (results.Count == 0)
        {
            User32.EnumWindows((hwnd, _) =>
            {
                if (!IsCandidateWindow(hwnd))
                {
                    return true;
                }

                var windowTitle = GetWindowTitle(hwnd);
                if (windowTitle.Contains(title, StringComparison.OrdinalIgnoreCase)
                    || title.Contains(windowTitle, StringComparison.OrdinalIgnoreCase))
                {
                    results.Add(hwnd);
                }

                return true;
            }, 0);
        }

        return OrderWindows(results);
    }

    private static bool TitleMatches(string windowTitle, string buttonName)
    {
        if (string.IsNullOrWhiteSpace(windowTitle) || string.IsNullOrWhiteSpace(buttonName))
        {
            return false;
        }

        if (string.Equals(windowTitle, buttonName, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (windowTitle.StartsWith(buttonName + " - ", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (buttonName.StartsWith(windowTitle + " - ", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }

    private static bool IsCandidateWindow(nint hwnd)
    {
        if (!User32.IsWindowVisible(hwnd))
        {
            return false;
        }

        var exStyle = (WindowExtendedStyle)User32.GetWindowLong(hwnd, WindowLongIndex.ExStyle);
        if (exStyle.HasFlag(WindowExtendedStyle.ToolWindow)
            && !exStyle.HasFlag(WindowExtendedStyle.AppWindow))
        {
            return false;
        }

        var owner = User32.GetWindow(hwnd, GetWindowType.Owner);
        if (owner != 0)
        {
            var ownerExStyle = (WindowExtendedStyle)User32.GetWindowLong(owner, WindowLongIndex.ExStyle);
            if (ownerExStyle.HasFlag(WindowExtendedStyle.AppWindow))
            {
                return false;
            }
        }

        return GetWindowTitle(hwnd).Length > 0;
    }

    private static List<nint> OrderWindows(List<nint> windows)
    {
        var foreground = User32.GetForegroundWindow();
        return windows
            .Distinct()
            .OrderByDescending(hwnd => hwnd == foreground)
            .ThenBy(GetWindowTitle)
            .ToList();
    }

    private static string GetWindowTitle(nint hwnd)
    {
        var length = User32.GetWindowTextLength(hwnd);
        if (length <= 0)
        {
            return string.Empty;
        }

        var builder = new StringBuilder(length + 1);
        _ = User32.GetWindowText(hwnd, builder, builder.Capacity);
        return builder.ToString();
    }

    private static string GetAppUserModelId(nint hwnd)
    {
        var iid = typeof(IPropertyStore).GUID;
        var hr = Shell32.SHGetPropertyStoreForWindow(hwnd, ref iid, out var store);
        if (hr != 0 || store is null)
        {
            return string.Empty;
        }

        var key = Shell32.PkeyAppUserModelId;
        var pv = default(PROPVARIANT);
        try
        {
            hr = store.GetValue(ref key, out pv);
            if (hr != 0 || pv.Vt != Ole32.VtLpWSTR || pv.PointerValue == 0)
            {
                return string.Empty;
            }

            return Marshal.PtrToStringUni(pv.PointerValue) ?? string.Empty;
        }
        finally
        {
            if (pv.Vt != 0)
            {
                _ = Ole32.PropVariantClear(ref pv);
            }
        }
    }
}
