using System.Runtime.InteropServices;

namespace Mjolnir.Native;

[ComImport]
[Guid("56FDF342-FD6D-11d0-958A-006097C9A090")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ITaskbarList
{
    void HrInit();

    void AddTab(nint hwnd);

    void DeleteTab(nint hwnd);

    void ActivateTab(nint hwnd);

    void SetActiveAlt(nint hwnd);
}

[ComImport]
[Guid("56FDF344-FD6D-11d0-958A-006097C9A090")]
internal class CTaskbarList;

internal static class TaskbarList
{
    private static readonly object Lock = new();
    private static ITaskbarList? _instance;
    private static bool _initialized;

    internal static void ActivateTab(nint hwnd)
    {
        if (hwnd == 0)
        {
            return;
        }

        try
        {
            var taskbar = GetInstance();
            taskbar.ActivateTab(hwnd);
            taskbar.SetActiveAlt(hwnd);
        }
        catch
        {
            // Taskbar COM can fail on some builds; foreground helpers still run.
        }
    }

    private static ITaskbarList GetInstance()
    {
        lock (Lock)
        {
            if (_instance is null)
            {
                _instance = (ITaskbarList)new CTaskbarList();
            }

            if (!_initialized)
            {
                _instance.HrInit();
                _initialized = true;
            }

            return _instance;
        }
    }
}
