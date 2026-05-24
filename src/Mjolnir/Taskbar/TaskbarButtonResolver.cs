using Mjolnir.Interop;
using Mjolnir.Native;

namespace Mjolnir.Taskbar;

internal sealed class TaskbarButtonInfo
{
    public required string Name { get; init; }
    public required string RawName { get; init; }
    public required string AutomationId { get; init; }
    public required string ClassName { get; init; }
    public nint NativeWindowHandle { get; init; }
    public int ProcessId { get; init; }
}

internal static class TaskbarButtonResolver
{
    private static readonly string[] TaskbarButtonClassMarkers =
    [
        "Taskbar.TaskListButton",
        "TaskListButton",
        "MSTaskListWClass",
        "MSTaskSwWClass"
    ];

    private static readonly string[] ExcludedButtonNames =
    [
        "Start",
        "Search",
        "Task View",
        "Widgets",
        "Copilot",
        "Show Hidden Icons"
    ];

    internal static TaskbarButtonInfo? Resolve(POINT clickPoint, UiAutomationSession automation)
    {
        var fromEnumeration = ResolveByTaskbarEnumeration(clickPoint, automation);
        if (fromEnumeration is not null)
        {
            return fromEnumeration;
        }

        var element = automation.ElementFromPoint(clickPoint);
        if (element is null)
        {
            return null;
        }

        var fromPoint = FindTaskbarButton(automation, element);
        return fromPoint is null ? null : ToButtonInfo(fromPoint);
    }

    private static TaskbarButtonInfo? ResolveByTaskbarEnumeration(POINT clickPoint, UiAutomationSession automation)
    {
        UiAutomationElement? bestMatch = null;
        var bestArea = int.MaxValue;

        foreach (var trayHwnd in TaskbarHitTest.EnumerateTrayWindows())
        {
            if (trayHwnd == 0)
            {
                continue;
            }

            if (!User32.GetWindowRect(trayHwnd, out var trayRect) || !ContainsPoint(trayRect, clickPoint))
            {
                continue;
            }

            var trayRoot = automation.ElementFromHandle(trayHwnd);
            if (trayRoot is null)
            {
                continue;
            }

            foreach (var candidate in automation.EnumerateSubtree(trayRoot))
            {
                if (!IsTaskbarButton(candidate))
                {
                    continue;
                }

                var rect = candidate.BoundingRectangle;
                if (rect.Width <= 0 || rect.Height <= 0 || !ContainsPoint(rect, clickPoint))
                {
                    continue;
                }

                var area = rect.Width * rect.Height;
                if (area < bestArea)
                {
                    bestArea = area;
                    bestMatch = candidate;
                }
            }
        }

        return bestMatch is null ? null : ToButtonInfo(bestMatch);
    }

    private static TaskbarButtonInfo ToButtonInfo(UiAutomationElement button)
    {
        var rawName = button.Name;
        return new TaskbarButtonInfo
        {
            RawName = rawName,
            Name = TaskbarButtonNameParser.Normalize(rawName),
            AutomationId = button.AutomationId,
            ClassName = button.ClassName,
            NativeWindowHandle = button.NativeWindowHandle,
            ProcessId = button.ProcessId
        };
    }

    private static UiAutomationElement? FindTaskbarButton(UiAutomationSession automation, UiAutomationElement start)
    {
        var current = start;
        for (var depth = 0; depth < 16 && current is not null; depth++)
        {
            if (IsTaskbarButton(current))
            {
                return current;
            }

            current = automation.GetParent(current);
        }

        return IsTaskbarButton(start) ? start : null;
    }

    private static bool IsTaskbarButton(UiAutomationElement element)
    {
        var className = element.ClassName;
        if (TaskbarButtonClassMarkers.Any(marker =>
                className.Contains(marker, StringComparison.OrdinalIgnoreCase)))
        {
            return !IsExcludedName(element.Name);
        }

        if (element.ControlType == (int)ControlType.Button && !string.IsNullOrWhiteSpace(element.Name))
        {
            return !IsExcludedName(element.Name);
        }

        return false;
    }

    private static bool IsExcludedName(string name)
    {
        return ExcludedButtonNames.Any(excluded =>
            name.Contains(excluded, StringComparison.OrdinalIgnoreCase));
    }

    private static bool ContainsPoint(RECT rect, POINT point)
    {
        return point.X >= rect.Left
               && point.X < rect.Right
               && point.Y >= rect.Top
               && point.Y < rect.Bottom;
    }
}
