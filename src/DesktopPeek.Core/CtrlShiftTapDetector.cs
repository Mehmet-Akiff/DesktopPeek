namespace DesktopPeek.Core;

/// <summary>
/// Pure state machine that detects a clean Ctrl+Shift tap without interfering with
/// Ctrl+Shift+&lt;key&gt; shortcuts or AltGr combinations, and supports hardware-state resync.
/// </summary>
public sealed class CtrlShiftTapDetector
{
    public const uint VK_SHIFT = 0x10;
    public const uint VK_CONTROL = 0x11;
    public const uint VK_LSHIFT = 0xA0;
    public const uint VK_RSHIFT = 0xA1;
    public const uint VK_LCONTROL = 0xA2;
    public const uint VK_RCONTROL = 0xA3;

    private bool _lCtrlDown;
    private bool _rCtrlDown;
    private bool _lShiftDown;
    private bool _rShiftDown;
    private bool _genericCtrlDown;
    private bool _genericShiftDown;
    private bool _comboArmed;
    private bool _otherKeyPressed;

    private bool CtrlDown => _lCtrlDown || _rCtrlDown || _genericCtrlDown;
    private bool ShiftDown => _lShiftDown || _rShiftDown || _genericShiftDown;

    public void SyncModifierState(bool lCtrlDown, bool rCtrlDown, bool lShiftDown, bool rShiftDown)
    {
        _lCtrlDown &= lCtrlDown;
        _rCtrlDown &= rCtrlDown;
        _lShiftDown &= lShiftDown;
        _rShiftDown &= rShiftDown;

        if (!lCtrlDown && !rCtrlDown)
            _genericCtrlDown = false;
        if (!lShiftDown && !rShiftDown)
            _genericShiftDown = false;

        if (!CtrlDown && !ShiftDown)
        {
            _comboArmed = false;
            _otherKeyPressed = false;
        }
    }

    /// <summary>
    /// Processes a single key event. Returns true once when a clean Ctrl+Shift tap completes.
    /// </summary>
    public bool ProcessKey(uint vkCode, bool isKeyDown)
    {
        bool isCtrl = vkCode is VK_LCONTROL or VK_RCONTROL or VK_CONTROL;
        bool isShift = vkCode is VK_LSHIFT or VK_RSHIFT or VK_SHIFT;

        if (isCtrl || isShift)
        {
            switch (vkCode)
            {
                case VK_LCONTROL:
                    _lCtrlDown = isKeyDown;
                    break;
                case VK_RCONTROL:
                    _rCtrlDown = isKeyDown;
                    break;
                case VK_CONTROL:
                    _genericCtrlDown = isKeyDown;
                    break;
                case VK_LSHIFT:
                    _lShiftDown = isKeyDown;
                    break;
                case VK_RSHIFT:
                    _rShiftDown = isKeyDown;
                    break;
                case VK_SHIFT:
                    _genericShiftDown = isKeyDown;
                    break;
            }

            if (isKeyDown)
            {
                if (CtrlDown && ShiftDown && !_otherKeyPressed)
                {
                    _comboArmed = true;
                }
            }
            else if (!CtrlDown && !ShiftDown)
            {
                bool shouldTrigger = _comboArmed && !_otherKeyPressed;
                _comboArmed = false;
                _otherKeyPressed = false;
                return shouldTrigger;
            }
        }
        else if (isKeyDown && (CtrlDown || ShiftDown))
        {
            _otherKeyPressed = true;
            _comboArmed = false;
        }

        return false;
    }
}
