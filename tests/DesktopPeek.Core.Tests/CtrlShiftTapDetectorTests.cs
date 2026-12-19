using DesktopPeek.Core;

namespace DesktopPeek.Core.Tests;

public class CtrlShiftTapDetectorTests
{
    private const uint VK_LSHIFT = 0xA0;
    private const uint VK_RSHIFT = 0xA1;
    private const uint VK_LCONTROL = 0xA2;
    private const uint VK_RCONTROL = 0xA3;
    private const uint VK_T = 0x54;
    private const uint VK_A = 0x41;
    private const uint VK_RMENU = 0xA5;

    [Theory]
    [InlineData(VK_LCONTROL, VK_LSHIFT)]
    [InlineData(VK_LSHIFT, VK_LCONTROL)]
    [InlineData(VK_RCONTROL, VK_RSHIFT)]
    [InlineData(VK_LCONTROL, VK_RSHIFT)]
    [InlineData(VK_RCONTROL, VK_LSHIFT)]
    public void OnKey_CleanCtrlShiftTap_TriggersOnce(uint first, uint second)
    {
        var detector = new CtrlShiftTapDetector();

        Assert.False(detector.ProcessKey(first, isKeyDown: true));
        Assert.False(detector.ProcessKey(second, isKeyDown: true));
        Assert.False(detector.ProcessKey(second, isKeyDown: false));
        Assert.True(detector.ProcessKey(first, isKeyDown: false));
    }

    [Fact]
    public void OnKey_CtrlShiftHeldWithAutoRepeat_TriggersOnceOnFinalRelease()
    {
        var detector = new CtrlShiftTapDetector();

        Assert.False(detector.ProcessKey(VK_LCONTROL, true));
        Assert.False(detector.ProcessKey(VK_LCONTROL, true)); // repeat
        Assert.False(detector.ProcessKey(VK_LSHIFT, true));
        Assert.False(detector.ProcessKey(VK_LSHIFT, true));   // repeat
        Assert.False(detector.ProcessKey(VK_LSHIFT, false));
        Assert.True(detector.ProcessKey(VK_LCONTROL, false));
        Assert.False(detector.ProcessKey(VK_LCONTROL, false));
    }

    [Fact]
    public void OnKey_CtrlShiftWithAnotherKey_DoesNotTrigger()
    {
        var detector = new CtrlShiftTapDetector();

        Assert.False(detector.ProcessKey(VK_LCONTROL, true));
        Assert.False(detector.ProcessKey(VK_LSHIFT, true));
        Assert.False(detector.ProcessKey(VK_T, true));
        Assert.False(detector.ProcessKey(VK_T, false));
        Assert.False(detector.ProcessKey(VK_LSHIFT, false));
        Assert.False(detector.ProcessKey(VK_LCONTROL, false));
    }

    [Fact]
    public void OnKey_TypingCapitalThenPressingCtrl_DoesNotTrigger()
    {
        var detector = new CtrlShiftTapDetector();

        Assert.False(detector.ProcessKey(VK_LSHIFT, true));
        Assert.False(detector.ProcessKey(VK_A, true));
        Assert.False(detector.ProcessKey(VK_A, false));
        Assert.False(detector.ProcessKey(VK_LCONTROL, true));
        Assert.False(detector.ProcessKey(VK_LSHIFT, false));
        Assert.False(detector.ProcessKey(VK_LCONTROL, false));
    }

    [Fact]
    public void OnKey_StaleModifierStateClearedByHardwareSync_StillTriggers()
    {
        var detector = new CtrlShiftTapDetector();

        // Simulate a missed key-up (e.g. from elevated window focus or Win+L)
        detector.ProcessKey(VK_LCONTROL, true);

        // Hardware reports LControl is NOT actually down anymore
        detector.SyncModifierState(lCtrlDown: false, rCtrlDown: false, lShiftDown: false, rShiftDown: false);

        // Subsequent clean Ctrl+Shift tap should trigger normally
        Assert.False(detector.ProcessKey(VK_LCONTROL, true));
        Assert.False(detector.ProcessKey(VK_LSHIFT, true));
        Assert.False(detector.ProcessKey(VK_LSHIFT, false));
        Assert.True(detector.ProcessKey(VK_LCONTROL, false));
    }

    [Fact]
    public void OnKey_AltGrPlusShift_DoesNotTrigger()
    {
        var detector = new CtrlShiftTapDetector();

        // Turkish AltGr emits LCtrl + RMenu
        Assert.False(detector.ProcessKey(VK_LCONTROL, true));
        Assert.False(detector.ProcessKey(VK_RMENU, true));
        Assert.False(detector.ProcessKey(VK_LSHIFT, true));
        Assert.False(detector.ProcessKey(VK_LSHIFT, false));
        Assert.False(detector.ProcessKey(VK_RMENU, false));
        Assert.False(detector.ProcessKey(VK_LCONTROL, false));
    }

    [Fact]
    public void OnKey_TwoConsecutiveTaps_BothTrigger()
    {
        var detector = new CtrlShiftTapDetector();

        detector.ProcessKey(VK_LCONTROL, true);
        detector.ProcessKey(VK_LSHIFT, true);
        detector.ProcessKey(VK_LSHIFT, false);
        Assert.True(detector.ProcessKey(VK_LCONTROL, false));

        detector.ProcessKey(VK_LCONTROL, true);
        detector.ProcessKey(VK_LSHIFT, true);
        detector.ProcessKey(VK_LCONTROL, false);
        Assert.True(detector.ProcessKey(VK_LSHIFT, false));
    }

    [Fact]
    public void OnKey_NormalControlKeyUpAndShiftKeyUpGenericVks_AlsoWork()
    {
        const uint VK_SHIFT = 0x10;
        const uint VK_CONTROL = 0x11;
        var detector = new CtrlShiftTapDetector();

        Assert.False(detector.ProcessKey(VK_CONTROL, true));
        Assert.False(detector.ProcessKey(VK_SHIFT, true));
        Assert.False(detector.ProcessKey(VK_SHIFT, false));
        Assert.True(detector.ProcessKey(VK_CONTROL, false));
    }

    [Fact]
    public void OnKey_ReleaseOneAfterBothPressed_TriggersWhenSecondPressedIfUserHoldsShiftAndTapsCtrl()
    {
        // Ensures holding both and releasing one before releasing the other only fires once, on the final release.
        var detector = new CtrlShiftTapDetector();

        Assert.False(detector.ProcessKey(VK_LCONTROL, true));
        Assert.False(detector.ProcessKey(VK_LSHIFT, true));
        Assert.False(detector.ProcessKey(VK_LCONTROL, false));
        Assert.True(detector.ProcessKey(VK_LSHIFT, false));
    }
}
