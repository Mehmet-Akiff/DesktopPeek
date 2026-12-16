namespace DesktopPeek.Core;

[Flags]
public enum HotkeyModifiers : uint
{
    None = 0x0000,
    Alt = 0x0001,
    Control = 0x0002,
    Shift = 0x0004,
    Win = 0x0008
}

public readonly record struct HotkeySpec(HotkeyModifiers Modifiers, uint VirtualKey);

/// <summary>
/// Parses human-readable hotkey strings (e.g. "Ctrl+Alt+D", "F9") into Win32 RegisterHotKey values.
/// </summary>
public static class HotkeyParser
{
    private static readonly Dictionary<string, uint> SpecialKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SPACE"] = 0x20,
        ["TAB"] = 0x09,
        ["ESC"] = 0x1B,
        ["ESCAPE"] = 0x1B,
        ["PAUSE"] = 0x13,
        ["INSERT"] = 0x2D,
        ["HOME"] = 0x24,
        ["END"] = 0x23,
        ["F1"] = 0x70,
        ["F2"] = 0x71,
        ["F3"] = 0x72,
        ["F4"] = 0x73,
        ["F5"] = 0x74,
        ["F6"] = 0x75,
        ["F7"] = 0x76,
        ["F8"] = 0x77,
        ["F9"] = 0x78,
        ["F10"] = 0x79,
        ["F11"] = 0x7A,
        ["F12"] = 0x7B
    };

    public static bool TryParse(string? input, out HotkeySpec spec)
    {
        spec = default;
        if (string.IsNullOrWhiteSpace(input))
            return false;

        var parts = input.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
            return false;

        var modifiers = HotkeyModifiers.None;
        uint? vk = null;

        foreach (var part in parts)
        {
            if (part.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) ||
                part.Equals("Control", StringComparison.OrdinalIgnoreCase))
            {
                modifiers |= HotkeyModifiers.Control;
            }
            else if (part.Equals("Alt", StringComparison.OrdinalIgnoreCase))
            {
                modifiers |= HotkeyModifiers.Alt;
            }
            else if (part.Equals("Shift", StringComparison.OrdinalIgnoreCase))
            {
                modifiers |= HotkeyModifiers.Shift;
            }
            else if (part.Equals("Win", StringComparison.OrdinalIgnoreCase) ||
                     part.Equals("Windows", StringComparison.OrdinalIgnoreCase))
            {
                modifiers |= HotkeyModifiers.Win;
            }
            else
            {
                if (vk.HasValue)
                    return false; // multiple main keys

                if (SpecialKeys.TryGetValue(part, out var specialVk))
                {
                    vk = specialVk;
                }
                else if (part.Length == 1 && char.IsLetterOrDigit(part[0]))
                {
                    vk = (uint)char.ToUpperInvariant(part[0]);
                }
                else
                {
                    return false;
                }
            }
        }

        if (!vk.HasValue)
            return false;

        spec = new HotkeySpec(modifiers, vk.Value);
        return true;
    }
}
