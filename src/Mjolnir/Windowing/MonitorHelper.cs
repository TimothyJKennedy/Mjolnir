using System.Runtime.InteropServices;
using Mjolnir.Native;

namespace Mjolnir.Windowing;

internal static class MonitorHelper
{
    internal static RECT GetWorkAreaForPoint(POINT point)
    {
        var monitor = User32.MonitorFromPoint(point, MonitorDefaultTo.Nearest);
        var info = new MONITORINFO { CbSize = Marshal.SizeOf<MONITORINFO>() };
        if (!User32.GetMonitorInfo(monitor, ref info))
        {
            return default;
        }

        return info.RcWork;
    }
}
