using System.Diagnostics;
using System.Runtime.InteropServices;
using DesktopPeek.Core;

namespace DesktopPeek.App;

/// <summary>
/// Lightweight low-level mouse hook that detects clicks on the desktop surface without blocking input.
/// </summary>
public sealed class DesktopMouseHook : IDisposable
{
    private const int WH_MOUSE_LL = 14;
    private const int WM_LBUTTONUP = 0x0202;
    private const int WM_RBUTTONUP = 0x0205;
    private const int WM_MBUTTONUP = 0x0208;

    private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSLLHOOKSTRUCT
    {
        public POINT pt;
        public uint mouseData;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    private readonly LowLevelMouseProc _proc;
    private readonly Control _marshalControl;
    private readonly Action _onRightClick;
    private readonly Action _onMiddleClick;
    private readonly Action _onDoubleClick;
    private IntPtr _hookId = IntPtr.Zero;

    private long _lastLeftClickTick;
    private POINT _lastLeftClickPoint;

    public DesktopMouseHook(
        Control marshalControl,
        Action onRightClick,
        Action onMiddleClick,
        Action onDoubleClick)
    {
        _marshalControl = marshalControl;
        _onRightClick = onRightClick;
        _onMiddleClick = onMiddleClick;
        _onDoubleClick = onDoubleClick;
        _proc = HookCallback;
    }

    public void Install()
    {
        if (_hookId != IntPtr.Zero)
            return;

        using var curProcess = Process.GetCurrentProcess();
        using var curModule = curProcess.MainModule!;
        _hookId = SetWindowsHookEx(WH_MOUSE_LL, _proc, GetModuleHandle(curModule.ModuleName), 0);
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int msg = wParam.ToInt32();
            if (msg == WM_RBUTTONUP || msg == WM_MBUTTONUP || msg == WM_LBUTTONUP)
            {
                var info = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
                int x = info.pt.X;
                int y = info.pt.Y;

                if (msg == WM_RBUTTONUP)
                {
                    DispatchIfDesktop(x, y, _onRightClick);
                }
                else if (msg == WM_MBUTTONUP)
                {
                    DispatchIfDesktop(x, y, _onMiddleClick);
                }
                else if (msg == WM_LBUTTONUP)
                {
                    long now = Environment.TickCount64;
                    var dblSize = SystemInformation.DoubleClickSize;
                    bool withinTime = (now - _lastLeftClickTick) <= SystemInformation.DoubleClickTime;
                    bool withinDist = Math.Abs(x - _lastLeftClickPoint.X) <= dblSize.Width &&
                                      Math.Abs(y - _lastLeftClickPoint.Y) <= dblSize.Height;

                    if (withinTime && withinDist)
                    {
                        _lastLeftClickTick = 0;
                        DispatchIfDesktop(x, y, _onDoubleClick);
                    }
                    else
                    {
                        _lastLeftClickTick = now;
                        _lastLeftClickPoint = info.pt;
                    }
                }
            }
        }

        return CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    private void DispatchIfDesktop(int x, int y, Action callback)
    {
        if (_marshalControl.IsDisposed || !_marshalControl.IsHandleCreated)
            return;

        _marshalControl.BeginInvoke(() =>
        {
            if (Win32DesktopSurface.IsDesktopPoint(x, y))
            {
                callback();
            }
        });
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
