using DesktopPeek.Core;

namespace DesktopPeek.Core.Tests;

public class HotkeyParserTests
{
    [Fact]
    public void TryParse_CtrlAltD_ReturnsExpectedModifiersAndVirtualKey()
    {
        var ok = HotkeyParser.TryParse("Ctrl+Alt+D", out var spec);

        Assert.True(ok);
        Assert.Equal(HotkeyModifiers.Control | HotkeyModifiers.Alt, spec.Modifiers);
        Assert.Equal((uint)'D', spec.VirtualKey);
    }

    [Fact]
    public void TryParse_F9_ReturnsNoModifiersAndF9Key()
    {
        var ok = HotkeyParser.TryParse("F9", out var spec);

        Assert.True(ok);
        Assert.Equal(HotkeyModifiers.None, spec.Modifiers);
        Assert.Equal(0x78u, spec.VirtualKey); // VK_F9
    }

    [Fact]
    public void TryParse_InvalidString_ReturnsFalse()
    {
        var ok = HotkeyParser.TryParse("Invalid+Key+XYZ", out _);

        Assert.False(ok);
    }
}
