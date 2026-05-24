using Mjolnir.Interop;
using Mjolnir.Native;

namespace Mjolnir.Taskbar;

internal sealed class TaskbarButtonInfo
{
    public required string Name { get; init; }
    public required string AutomationId { get; init; }
    public required string ClassName { get; init; }
    public nint NativeWindowHandle { get; init; }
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

    internal static TaskbarButtonInfo? Resolve(POINT clickPoint)
    {
        using var automation = new UiAutomationSession();
        var element = automation.ElementFromPoint(clickPoint);
        if (element is null)
        {
            return null;
        }

        var button = FindTaskbarButton(automation, element);
        if (button is null)
        {
            return null;
        }

        return new TaskbarButtonInfo
        {
            Name = NormalizeButtonName(button.Name),
            AutomationId = button.AutomationId,
            ClassName = button.ClassName,
            NativeWindowHandle = button.NativeWindowHandle
        };
    }

    private static UiAutomationElement? FindTaskbarButton(UiAutomationSession automation, UiAutomationElement start)
    {
        var current = start;
        for (var depth = 0; depth < 12 && current is not null; depth++)
        {
            if (IsTaskbarButton(current))
            {
                return current;
            }

            current = automation.GetParent(current);
        }

        if (IsTaskbarButton(start))
        {
            return start;
        }

        return null;
    }

    private static bool IsTaskbarButton(UiAutomationElement element)
    {
        var className = element.ClassName;
        if (TaskbarButtonClassMarkers.Any(marker =>
                className.Contains(marker, StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        if (element.ControlType == (int)ControlType.Button && !string.IsNullOrWhiteSpace(element.Name))
        {
            var name = element.Name;
            if (!name.Contains("Start", StringComparison.OrdinalIgnoreCase)
                && !name.Contains("Search", StringComparison.OrdinalIgnoreCase)
                && !name.Contains("Task View", StringComparison.OrdinalIgnoreCase)
                && !name.Contains("Widgets", StringComparison.OrdinalIgnoreCase)
                && !name.Contains("Copilot", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string NormalizeButtonName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        const string runningSuffix = " - Running window";
        if (name.EndsWith(runningSuffix, StringComparison.OrdinalIgnoreCase))
        {
            return name[..^runningSuffix.Length];
        }

        var windowCountIndex = name.LastIndexOf(" window", StringComparison.OrdinalIgnoreCase);
        if (windowCountIndex > 0 && name.Contains(" windows", StringComparison.OrdinalIgnoreCase))
        {
            var dashIndex = name.LastIndexOf(" - ", windowCountIndex, StringComparison.Ordinal);
            if (dashIndex > 0)
            {
                return name[..dashIndex];
            }
        }

        return name;
    }
}
