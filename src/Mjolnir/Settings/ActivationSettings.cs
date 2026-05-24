namespace Mjolnir.Settings;

internal sealed class ActivationSettings
{
    public bool UseAlt { get; set; } = true;
    public bool UseCtrl { get; set; }
    public bool UseShift { get; set; }
    public int MainKey { get; set; } = 0x43;

    public ActivationSettings Clone()
    {
        return new ActivationSettings
        {
            UseAlt = UseAlt,
            UseCtrl = UseCtrl,
            UseShift = UseShift,
            MainKey = MainKey
        };
    }

    public bool IsConfigured => UseAlt || UseCtrl || UseShift || MainKey != 0;

    public bool IsValid => UseAlt || UseCtrl || UseShift;

    public string ToDisplayString()
    {
        var parts = new List<string>();
        if (UseCtrl)
        {
            parts.Add("Ctrl");
        }

        if (UseAlt)
        {
            parts.Add("Alt");
        }

        if (UseShift)
        {
            parts.Add("Shift");
        }

        if (MainKey != 0)
        {
            parts.Add(GetKeyDisplayName(MainKey));
        }

        if (parts.Count == 0)
        {
            parts.Add("(not set)");
        }

        return string.Join(" + ", parts) + " + Click";
    }

    internal static string GetKeyDisplayName(int virtualKey)
    {
        if (virtualKey is >= 0x41 and <= 0x5A)
        {
            return ((char)virtualKey).ToString();
        }

        if (virtualKey is >= 0x30 and <= 0x39)
        {
            return ((char)virtualKey).ToString();
        }

        if (virtualKey is >= 0x60 and <= 0x69)
        {
            return "Num " + (virtualKey - 0x60);
        }

        return virtualKey switch
        {
            0x20 => "Space",
            0x0D => "Enter",
            0x1B => "Esc",
            0x09 => "Tab",
            0x08 => "Backspace",
            0x2E => "Delete",
            0x24 => "Home",
            0x23 => "End",
            0x21 => "Page Up",
            0x22 => "Page Down",
            0x25 => "Left",
            0x26 => "Up",
            0x27 => "Right",
            0x28 => "Down",
            _ => $"Key 0x{virtualKey:X}"
        };
    }
}
