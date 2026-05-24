using System.Runtime.InteropServices;
using Mjolnir.Native;

namespace Mjolnir.Windowing;

internal static class WindowFlashHelper
{
    internal static void StopFlashing(nint hwnd)
    {
        if (hwnd == 0)
        {
            return;
        }

        var info = new FlashWindowInfo
        {
            CbSize = (uint)Marshal.SizeOf<FlashWindowInfo>(),
            Hwnd = hwnd,
            DwFlags = FlashWindowFlags.Stop
        };

        User32.FlashWindowEx(ref info);
    }

    internal static void StopFlashing(IEnumerable<nint> windows)
    {
        foreach (var hwnd in windows)
        {
            StopFlashing(hwnd);
        }
    }
}
