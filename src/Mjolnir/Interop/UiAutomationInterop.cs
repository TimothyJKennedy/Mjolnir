using System.Reflection;
using System.Runtime.InteropServices;
using Mjolnir.Native;

namespace Mjolnir.Interop;

internal sealed class UiAutomationSession : IDisposable
{
    private static readonly Guid ClsidCuiAutomation = new("FF48DBA4-60EF-4211-8B25-92A79141FD04");

    private readonly object _automation;
    private readonly PropertyInfo? _rawViewWalkerProperty;

    public UiAutomationSession()
    {
        var type = Type.GetTypeFromCLSID(ClsidCuiAutomation)
                   ?? throw new InvalidOperationException("UI Automation is unavailable.");
        _automation = Activator.CreateInstance(type)
                      ?? throw new InvalidOperationException("Failed to create UI Automation.");
        _rawViewWalkerProperty = type.GetProperty("RawViewWalker");
    }

    public UiAutomationElement? ElementFromPoint(POINT point)
    {
        var tagPoint = new TagPoint { X = point.X, Y = point.Y };
        var element = _automation.GetType().InvokeMember(
            "ElementFromPoint",
            BindingFlags.InvokeMethod,
            binder: null,
            target: _automation,
            args: [tagPoint]);

        return element is null ? null : new UiAutomationElement(element);
    }

    public UiAutomationElement? GetParent(UiAutomationElement element)
    {
        var walker = _rawViewWalkerProperty?.GetValue(_automation);
        if (walker is null)
        {
            return null;
        }

        var parent = walker.GetType().InvokeMember(
            "GetParentElement",
            BindingFlags.InvokeMethod,
            binder: null,
            target: walker,
            args: [element.Raw]);

        return parent is null ? null : new UiAutomationElement(parent);
    }

    public void Dispose()
    {
        if (_automation is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TagPoint
    {
        public int X;
        public int Y;
    }
}

internal sealed class UiAutomationElement
{
    private readonly object _element;
    private readonly Type _type;

    public UiAutomationElement(object element)
    {
        _element = element;
        _type = element.GetType();
    }

    internal object Raw => _element;

    public string Name => GetProperty<string>("CurrentName") ?? string.Empty;

    public string ClassName => GetProperty<string>("CurrentClassName") ?? string.Empty;

    public string AutomationId => GetProperty<string>("CurrentAutomationId") ?? string.Empty;

    public int ControlType => GetProperty<int>("CurrentControlType");

    public RECT BoundingRectangle
    {
        get
        {
            var rect = GetProperty<object>("CurrentBoundingRectangle");
            if (rect is null)
            {
                return default;
            }

            var rectType = rect.GetType();
            var left = (double)(rectType.GetProperty("left")?.GetValue(rect) ?? 0d);
            var top = (double)(rectType.GetProperty("top")?.GetValue(rect) ?? 0d);
            var width = (double)(rectType.GetProperty("width")?.GetValue(rect) ?? 0d);
            var height = (double)(rectType.GetProperty("height")?.GetValue(rect) ?? 0d);

            return new RECT
            {
                Left = (int)left,
                Top = (int)top,
                Right = (int)(left + width),
                Bottom = (int)(top + height)
            };
        }
    }

    public nint NativeWindowHandle
    {
        get
        {
            var value = GetProperty<object>("CurrentNativeWindowHandle");
            return value switch
            {
                int i => (nint)i,
                nint n => n,
                _ => 0
            };
        }
    }

    private T GetProperty<T>(string propertyName)
    {
        var property = _type.GetProperty(propertyName);
        if (property?.GetValue(_element) is T value)
        {
            return value;
        }

        return default!;
    }
}
