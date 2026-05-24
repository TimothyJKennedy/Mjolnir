using System.Runtime.InteropServices;
using Mjolnir.Native;

namespace Mjolnir.Hooks;

internal static class ChordState
{
    internal static bool IsAltCHeld()
    {
        bool altHeld = (User32.GetAsyncKeyState(User32.VkMenu) & 0x8000) != 0;
        bool cHeld = (User32.GetAsyncKeyState(User32.VkC) & 0x8000) != 0;
        return altHeld && cHeld;
    }
}
