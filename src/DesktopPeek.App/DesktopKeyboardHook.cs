using System.Runtime.InteropServices;
using DesktopPeek.Core;

namespace DesktopPeek.App;

/// <summary>
/// Lightweight low-level keyboard hook that detects a clean Ctrl+Shift tap without interfering
/// with Ctrl+Shift+&lt;key&gt; shortcuts, with GetAsyncKeyState resync to prevent stuck modifiers.
/// </summary>
public sealed class DesktopKeyboardHook : IDisposable
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_KEYUP = 0x0101;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int WM_SYSKEYUP = 0x0105;

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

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
    private readonly CtrlShiftTapDetector _detector = new();
    private IntPtr _hookId = IntPtr.Zero;

    public bool IsInstalled => _hookId != IntPtr.Zero;

    public DesktopKeyboardHook(Control marshalControl, Action onCtrlShiftTap)
    {
        _marshalControl = marshalControl;
        _onCtrlShiftTap = onCtrlShiftTap;
        _proc = HookCallback;
    }

    public bool Install()
    {
        if (_hookId != IntPtr.Zero)
            return true;

        IntPtr hMod = GetModuleHandle(null);
        _hookId = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, hMod, 0);
        if (_hookId == IntPtr.Zero)
        {
            int err = Marshal.GetLastWin32Error();
            AppLog.Error($"SetWindowsHookEx(WH_KEYBOARD_LL) failed with Win32 error {err}");
            return false;
        }

        AppLog.Info($"Keyboard hook installed (handle=0x{_hookId.ToInt64():X})");
        return true;
    }

    private static bool IsPhysicallyDown(uint vk) => (GetAsyncKeyState((int)vk) & 0x8000) != 0;

    private void SyncOtherModifiers(uint currentVk)
    {
        bool lCtrl = currentVk == CtrlShiftTapDetector.VK_LCONTROL || IsPhysicallyDown(CtrlShiftTapDetector.VK_LCONTROL);
        bool rCtrl = currentVk == CtrlShiftTapDetector.VK_RCONTROL || IsPhysicallyDown(CtrlShiftTapDetector.VK_RCONTROL);
        bool lShift = currentVk == CtrlShiftTapDetector.VK_LSHIFT || IsPhysicallyDown(CtrlShiftTapDetector.VK_LSHIFT);
        bool rShift = currentVk == CtrlShiftTapDetector.VK_RSHIFT || IsPhysicallyDown(CtrlShiftTapDetector.VK_RSHIFT);
        _detector.SyncModifierState(lCtrl, rCtrl, lShift, rShift);
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        try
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

                    // Prevent stuck modifier state after UAC/admin focus switches or Win+L.
                    if (isKeyDown)
                    {
                        SyncOtherModifiers(vk);
                    }

                    if (_detector.ProcessKey(vk, isKeyDown))
                    {
                        DispatchTap();
                    }
                }
            }
        }
        catch (Exception ex)
        {
            AppLog.Error($"HookCallback error: {ex.Message}");
        }

        return CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    private void DispatchTap()
    {
        if (_marshalControl.IsDisposed || !_marshalControl.IsHandleCreated)
            return;

        AppLog.Info("Ctrl+Shift tap detected -> toggling desktop icons");
        _marshalControl.BeginInvoke(_onCtrlShiftTap);
    }

    public void Dispose()
    {
        if (_hookId != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hookId);
            _hookId = IntPtr.Zero;
            AppLog.Info("Keyboard hook disposed");
        }
    }
}
