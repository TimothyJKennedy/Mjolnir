using FlaUI.Core.AutomationElements;
using FlaUI.UIA3;
using Mjolnir.Native;

namespace Mjolnir.Interop;

internal sealed class UiAutomationSession : IDisposable
{
    private readonly UIA3Automation _automation;

    public UiAutomationSession()
    {
        _automation = new UIA3Automation();
    }

    public UiAutomationElement? ElementFromPoint(POINT point)
    {
        try
        {
            var element = _automation.FromPoint(new System.Drawing.Point(point.X, point.Y));
            return element is null ? null : new UiAutomationElement(element);
        }
        catch
        {
            return null;
        }
    }

    public UiAutomationElement? ElementFromHandle(nint hwnd)
    {
        if (hwnd == 0)
        {
            return null;
        }

        try
        {
            var element = _automation.FromHandle(hwnd);
            return element is null ? null : new UiAutomationElement(element);
        }
        catch
        {
            return null;
        }
    }

    public UiAutomationElement? GetParent(UiAutomationElement element)
    {
        var parent = element.Element.Parent;
        return parent is null ? null : new UiAutomationElement(parent);
    }

    public IEnumerable<UiAutomationElement> EnumerateSubtree(UiAutomationElement root, int maxNodes = 500)
    {
        var count = 0;
        yield return root;

        foreach (var descendant in root.Element.FindAllDescendants())
        {
            if (++count >= maxNodes)
            {
                yield break;
            }

            yield return new UiAutomationElement(descendant);
        }
    }

    public void Dispose()
    {
        _automation.Dispose();
    }
}

internal sealed class UiAutomationElement
{
    internal AutomationElement Element { get; }

    public UiAutomationElement(AutomationElement element)
    {
        Element = element;
    }

    public string Name => Element.Name ?? string.Empty;

    public string ClassName => Element.ClassName ?? string.Empty;

    public string AutomationId => Element.AutomationId ?? string.Empty;

    public int ControlType => (int)Element.ControlType;

    public RECT BoundingRectangle
    {
        get
        {
            var rect = Element.BoundingRectangle;
            return new RECT
            {
                Left = (int)rect.Left,
                Top = (int)rect.Top,
                Right = (int)rect.Right,
                Bottom = (int)rect.Bottom
            };
        }
    }

    public nint NativeWindowHandle => Element.Properties.NativeWindowHandle.ValueOrDefault;

    public int ProcessId => Element.Properties.ProcessId.ValueOrDefault;
}
