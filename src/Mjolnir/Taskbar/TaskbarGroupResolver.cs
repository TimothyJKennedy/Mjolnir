using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Mjolnir.Native;

namespace Mjolnir.Taskbar;

internal static class TaskbarGroupResolver
{
    private static uint _explorerProcessId;

    internal static List<nint> ResolveWindows(TaskbarButtonInfo button)
    {
        if (LooksLikeAppUserModelId(button.AutomationId))
        {
            var byAutomationId = FindWindowsByAppUserModelId(button.AutomationId);
            if (byAutomationId.Count > 0)
            {
                return byAutomationId;
            }
        }

        if (IsFileExplorerButton(button.Name))
        {
            var explorerWindows = FindFileExplorerWindows();
            if (explorerWindows.Count > 0)
            {
                return explorerWindows;
            }
        }

        if (IsTaskManagerButton(button.Name))
        {
            var taskManagerWindows = FindTaskManagerWindows();
            if (taskManagerWindows.Count > 0)
            {
                return taskManagerWindows;
            }
        }

        if (!string.IsNullOrWhiteSpace(button.Name))
        {
            var processMatches = FindWindowsByProcessName(button.Name);
            if (processMatches.Count > 0)
            {
                return ExpandGroupFromSeed(RefineWindowsForButton(processMatches, button), button);
            }

            var titleMatches = FindWindowsByTitle(button.Name);
            if (titleMatches.Count > 0)
            {
                return ExpandGroupFromSeed(RefineWindowsForButton(titleMatches, button), button);
            }
        }

        if (button.NativeWindowHandle != 0
            && User32.IsWindowVisible(button.NativeWindowHandle)
            && IsWindowOwnedByButton(button))
        {
            return ExpandGroupFromSeed([button.NativeWindowHandle], button);
        }

        return [];
    }

    private static bool IsWindowOwnedByButton(TaskbarButtonInfo button)
    {
        User32.GetWindowThreadProcessId(button.NativeWindowHandle, out var windowProcessId);
        if (!IsExplorerProcess(windowProcessId))
        {
            return true;
        }

        return IsFileExplorerButton(button.Name);
    }

    private static bool IsFileExplorerButton(string name)
    {
        return name.Contains("File Explorer", StringComparison.OrdinalIgnoreCase)
               || string.Equals(name, "Explorer", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsTaskManagerButton(string name)
    {
        return name.Contains("Task Manager", StringComparison.OrdinalIgnoreCase)
               || name.Contains("Taskmgr", StringComparison.OrdinalIgnoreCase);
    }

    private static List<nint> FindTaskManagerWindows()
    {
        var results = new List<nint>();
        User32.EnumWindows((hwnd, _) =>
        {
            if (IsTaskManagerWindow(hwnd))
            {
                results.Add(hwnd);
            }

            return true;
        }, 0);

        var direct = User32.FindWindow("TaskManagerWindow", null);
        if (direct != 0 && IsTaskManagerWindow(direct) && !results.Contains(direct))
        {
            results.Add(direct);
        }

        return OrderWindows(results, null);
    }

    private static bool IsTaskManagerWindow(nint hwnd)
    {
        if (!User32.IsWindowVisible(hwnd))
        {
            return false;
        }

        var className = GetClassName(hwnd);
        if (!className.Equals("TaskManagerWindow", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        User32.GetWindowThreadProcessId(hwnd, out var processId);
        if (processId == 0)
        {
            return false;
        }

        try
        {
            using var process = Process.GetProcessById((int)processId);
            return process.ProcessName.Equals("taskmgr", StringComparison.OrdinalIgnoreCase)
                   || process.ProcessName.Equals("Taskmgr", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return true;
        }
    }

    private static List<nint> FindFileExplorerWindows()
    {
        var results = new List<nint>();
        User32.EnumWindows((hwnd, _) =>
        {
            if (!IsCandidateWindow(hwnd))
            {
                return true;
            }

            User32.GetWindowThreadProcessId(hwnd, out var processId);
            if (!IsExplorerProcess(processId))
            {
                return true;
            }

            if (IsFileExplorerWindow(hwnd))
            {
                results.Add(hwnd);
            }

            return true;
        }, 0);

        return OrderWindows(results, null);
    }

    private static bool IsFileExplorerWindow(nint hwnd)
    {
        var className = GetClassName(hwnd);
        if (className.Equals("CabinetWClass", StringComparison.OrdinalIgnoreCase)
            || className.Equals("ExploreWClass", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var title = GetWindowTitle(hwnd);
        return title.Contains("File Explorer", StringComparison.OrdinalIgnoreCase);
    }

    private static List<nint> ExpandGroupFromSeed(List<nint> seedWindows, TaskbarButtonInfo button)
    {
        var seed = PickBestSeed(seedWindows, button) ?? seedWindows[0];
        var appId = GetAppUserModelId(seed);
        if (!string.IsNullOrEmpty(appId) && LooksLikeAppUserModelId(appId))
        {
            var grouped = FindWindowsByAppUserModelId(appId);
            if (grouped.Count > 0)
            {
                return grouped;
            }
        }

        User32.GetWindowThreadProcessId(seed, out var processId);
        if (processId > 0 && !IsExplorerProcess(processId))
        {
            var byProcess = FindWindowsByProcessId(processId);
            if (byProcess.Count > 0)
            {
                return byProcess;
            }
        }

        return OrderWindows(seedWindows, button);
    }

    private static nint? PickBestSeed(List<nint> seeds, TaskbarButtonInfo button)
    {
        if (string.IsNullOrWhiteSpace(button.Name))
        {
            return seeds.FirstOrDefault();
        }

        return seeds
            .Select(hwnd => (Hwnd: hwnd, Title: GetWindowTitle(hwnd)))
            .OrderByDescending(x => TitleMatches(x.Title, button.Name))
            .ThenByDescending(x => x.Title.Contains(button.Name, StringComparison.OrdinalIgnoreCase))
            .Select(x => x.Hwnd)
            .FirstOrDefault();
    }

    private static bool LooksLikeAppUserModelId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return value.Contains('.', StringComparison.Ordinal)
               || value.Contains('!', StringComparison.Ordinal);
    }

    private static bool IsExplorerProcess(uint processId)
    {
        if (processId == 0)
        {
            return false;
        }

        if (_explorerProcessId == 0)
        {
            var explorer = Process.GetProcessesByName("explorer").FirstOrDefault();
            _explorerProcessId = explorer is not null ? (uint)explorer.Id : uint.MaxValue;
        }

        return processId == _explorerProcessId;
    }

    private static List<nint> FindWindowsByProcessId(uint processId)
    {
        if (IsExplorerProcess(processId))
        {
            return [];
        }

        var results = new List<nint>();
        User32.EnumWindows((hwnd, _) =>
        {
            User32.GetWindowThreadProcessId(hwnd, out var windowProcessId);
            if (windowProcessId != processId)
            {
                return true;
            }

            if (IsTaskManagerWindow(hwnd) || IsCandidateWindow(hwnd))
            {
                results.Add(hwnd);
            }

            return true;
        }, 0);

        return OrderWindows(results, null);
    }

    private static List<nint> FindWindowsByProcessName(string appName)
    {
        var results = new List<nint>();
        var guesses = BuildProcessNameGuesses(appName);

        foreach (var guess in guesses)
        {
            Process[] processes;
            try
            {
                processes = Process.GetProcessesByName(guess);
            }
            catch
            {
                continue;
            }

            foreach (var process in processes)
            {
                using (process)
                {
                    if (IsExplorerProcess((uint)process.Id) && !IsFileExplorerButton(appName))
                    {
                        continue;
                    }

                    var processWindows = FindWindowsByProcessId((uint)process.Id);
                    if (IsMmcProcess(guess))
                    {
                        processWindows = FilterMmcWindows(processWindows, appName);
                    }

                    results.AddRange(processWindows);

                    var mainWindow = process.MainWindowHandle;
                    if (mainWindow != 0
                        && (IsTaskManagerWindow(mainWindow) || IsCandidateWindow(mainWindow)))
                    {
                        if (!IsMmcProcess(guess) || TitleRelatesToApp(GetWindowTitle(mainWindow), appName))
                        {
                            results.Add(mainWindow);
                        }
                    }
                }
            }
        }

        return OrderWindows(results, null);
    }

    private static bool IsMmcProcess(string processName)
    {
        return processName.Equals("mmc", StringComparison.OrdinalIgnoreCase);
    }

    private static List<nint> FilterMmcWindows(List<nint> windows, string appName)
    {
        if (windows.Count <= 1)
        {
            return windows;
        }

        var filtered = windows
            .Where(hwnd => TitleRelatesToApp(GetWindowTitle(hwnd), appName))
            .ToList();

        return filtered.Count > 0 ? filtered : windows;
    }

    private static List<nint> RefineWindowsForButton(List<nint> windows, TaskbarButtonInfo button)
    {
        if (windows.Count <= 1 || string.IsNullOrWhiteSpace(button.Name))
        {
            return windows;
        }

        var refined = windows
            .Where(hwnd => TitleRelatesToApp(GetWindowTitle(hwnd), button.Name))
            .ToList();

        return refined.Count > 0 ? refined : windows;
    }

    private static IEnumerable<string> BuildProcessNameGuesses(string appName)
    {
        var guesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(appName))
        {
            return guesses;
        }

        guesses.Add(appName);
        guesses.Add(TaskbarButtonNameParser.GetProcessNameGuess(appName));

        if (appName.Contains(' '))
        {
            foreach (var part in appName.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (part.Length >= 3)
                {
                    guesses.Add(part);
                }
            }
        }

        if (appName.Equals("File Explorer", StringComparison.OrdinalIgnoreCase))
        {
            guesses.Add("explorer");
        }

        if (appName.Equals("Task Manager", StringComparison.OrdinalIgnoreCase))
        {
            guesses.Add("taskmgr");
        }

        if (appName.Equals("Device Manager", StringComparison.OrdinalIgnoreCase)
            || appName.Equals("Microsoft Management Console", StringComparison.OrdinalIgnoreCase))
        {
            guesses.Add("mmc");
        }

        foreach (var guess in guesses.ToList())
        {
            var lower = guess.ToLowerInvariant();
            if (!string.Equals(lower, guess, StringComparison.Ordinal))
            {
                guesses.Add(lower);
            }
        }

        return guesses;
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

        return OrderWindows(results, null);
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

        return OrderWindows(results, null);
    }

    private static bool TitleMatches(string windowTitle, string appName)
    {
        return TitleRelatesToApp(windowTitle, appName);
    }

    private static bool TitleRelatesToApp(string windowTitle, string appName)
    {
        if (string.IsNullOrWhiteSpace(windowTitle) || string.IsNullOrWhiteSpace(appName))
        {
            return false;
        }

        if (string.Equals(windowTitle, appName, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (windowTitle.StartsWith(appName, StringComparison.OrdinalIgnoreCase))
        {
            if (windowTitle.Length == appName.Length)
            {
                return true;
            }

            var next = windowTitle[appName.Length];
            if (next is ' ' or '-' or '(' or ':')
            {
                return true;
            }

            if (windowTitle.AsSpan(appName.Length).StartsWith(" on ", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        if (windowTitle.StartsWith(appName + " - ", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (windowTitle.EndsWith(" - " + appName, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (windowTitle.Contains(" - " + appName, StringComparison.OrdinalIgnoreCase))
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

        if (User32.GetWindow(hwnd, GetWindowType.Owner) != 0)
        {
            return false;
        }

        var exStyle = (WindowExtendedStyle)User32.GetWindowLong(hwnd, WindowLongIndex.ExStyle);
        if (exStyle.HasFlag(WindowExtendedStyle.ToolWindow)
            && !exStyle.HasFlag(WindowExtendedStyle.AppWindow))
        {
            return false;
        }

        return GetWindowTitle(hwnd).Length > 0;
    }

    private static List<nint> OrderWindows(List<nint> windows, TaskbarButtonInfo? button)
    {
        return windows
            .Distinct()
            .OrderByDescending(hwnd => button is not null && TitleMatches(GetWindowTitle(hwnd), button.Name))
            .ThenByDescending(hwnd => button is not null
                                      && GetWindowTitle(hwnd).Contains(button.Name, StringComparison.OrdinalIgnoreCase))
            .ThenBy(GetWindowTitle)
            .ToList();
    }

    private static string GetClassName(nint hwnd)
    {
        var builder = new StringBuilder(256);
        _ = User32.GetClassName(hwnd, builder, builder.Capacity);
        return builder.ToString();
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
