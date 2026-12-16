using System.Diagnostics;
using System.Runtime.InteropServices;

namespace DesktopPeek.App;

/// <summary>
/// Lightweight low-level keyboard hook that detects a clean Ctrl+Shift tap without interfering with Ctrl+Shift+&lt;key&gt; shortcuts.
/// </summary>
public sealed class DesktopKeyboardHook : IDisposable
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_KEYUP = 0x0101;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int WM_SYSKEYUP = 0x0105;

    private const uint VK_LSHIFT = 0xA0;
    private const uint VK_RSHIFT = 0xA1;
    private const uint VK_LCONTROL = 0xA2;
    private const uint VK_RCONTROL = 0xA3;

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    private readonly LowLevelKeyboardProc _proc;
    private readonly Control _marshalControl;
    private readonly Action _onCtrlShiftTap;
    private IntPtr _hookId = IntPtr.Zero;

    private bool _lCtrlDown;
    private bool _rCtrlDown;
    private bool _lShiftDown;
    private bool _rShiftDown;
    private bool _comboArmed;
    private bool _otherKeyPressed;

    private bool CtrlDown => _lCtrlDown || _rCtrlDown;
    private bool ShiftDown => _lShiftDown || _rShiftDown;

    public DesktopKeyboardHook(Control marshalControl, Action onCtrlShiftTap)
    {
        _marshalControl = marshalControl;
        _onCtrlShiftTap = onCtrlShiftTap;
        _proc = HookCallback;
    }

    public void Install()
    {
        if (_hookId != IntPtr.Zero)
            return;

        using var curProcess = Process.GetCurrentProcess();
        using var curModule = curProcess.MainModule!;
        _hookId = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(curModule.ModuleName), 0);
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int msg = wParam.ToInt32();
            bool isKeyDown = msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN;
            bool isKeyUp = msg == WM_KEYUP || msg == WM_SYSKEYUP;

            if (isKeyDown || isKeyUp)
            {
                var info = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
                uint vk = info.vkCode;

                bool isCtrl = vk == VK_LCONTROL || vk == VK_RCONTROL;
                bool isShift = vk == VK_LSHIFT || vk == VK_RSHIFT;

                if (isCtrl || isShift)
                {
                    if (vk == VK_LCONTROL) _lCtrlDown = isKeyDown;
                    else if (vk == VK_RCONTROL) _rCtrlDown = isKeyDown;
                    else if (vk == VK_LSHIFT) _lShiftDown = isKeyDown;
                    else if (vk == VK_RSHIFT) _rShiftDown = isKeyDown;

                    if (isKeyDown)
                    {
                        if (CtrlDown && ShiftDown && !_otherKeyPressed)
                        {
                            _comboArmed = true;
                        }
                    }
                    else if (!CtrlDown && !ShiftDown)
                    {
                        if (_comboArmed && !_otherKeyPressed)
                        {
                            DispatchTap();
                        }

                        _comboArmed = false;
                        _otherKeyPressed = false;
                    }
                }
                else if (isKeyDown)
                {
                    if (CtrlDown || ShiftDown)
                    {
                        _otherKeyPressed = true;
                        _comboArmed = false;
                    }
                }
            }
        }

        return CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    private void DispatchTap()
    {
        if (_marshalControl.IsDisposed || !_marshalControl.IsHandleCreated)
            return;

        _marshalControl.BeginInvoke(_onCtrlShiftTap);
    }

    public void Dispose()
    {
        if (_hookId != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hookId);
            _hookId = IntPtr.Zero;
        }
    }
}
