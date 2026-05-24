using Mjolnir.Native;
using Mjolnir.Settings;

namespace Mjolnir.Hooks;

internal static class ChordState
{
    internal static bool IsActivationHeld()
    {
        var settings = ActivationSettingsProvider.Current;

        if (!settings.IsValid)
        {
            return false;
        }

        if (settings.UseAlt && !IsKeyDown(User32.VkMenu))
        {
            return false;
        }

        if (settings.UseCtrl && !IsKeyDown(User32.VkControl))
        {
            return false;
        }

        if (settings.UseShift && !IsKeyDown(User32.VkShift))
        {
            return false;
        }

        if (settings.MainKey != 0 && !IsKeyDown(settings.MainKey))
        {
            return false;
        }

        return true;
    }

    private static bool IsKeyDown(int virtualKey)
    {
        return (User32.GetAsyncKeyState(virtualKey) & 0x8000) != 0;
    }
}
