using System.Runtime.InteropServices;
using System.Text;
using DesktopPeek.Core;

namespace DesktopPeek.App;

/// <summary>
/// Win32 implementation that locates and toggles the Windows desktop icon ListView (FolderView),
/// even when animated wallpaper hosts (Lively Wallpaper / Wallpaper Engine) reparent WorkerW.
/// </summary>
public sealed class Win32DesktopSurface : IDesktopSurface
{
    private const int SW_HIDE = 0;
    private const int SW_SHOW = 5;
    private const uint LVM_GETSELECTEDCOUNT = 0x1032;

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string? lpClassName, string? lpWindowName);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string? lpszClass, string? lpszWindow);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(POINT point);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetParent(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

    [DllImport("shell32.dll")]
    private static extern uint SHAppBarMessage(uint dwMessage, ref APPBARDATA pData);

    private const uint ABM_SETSTATE = 0x0000000A;
    private const int ABS_AUTOHIDE = 0x0000001;
    private const int ABS_ALWAYSONTOP = 0x0000002;

    [StructLayout(LayoutKind.Sequential)]
    private struct APPBARDATA
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uCallbackMessage;
        public uint uEdge;
        public RECT rc;
        public IntPtr lParam;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int left, top, right, bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LASTINPUTINFO
    {
        public uint cbSize;
        public uint dwTime;
    }

    public IntPtr FindDesktopListView()
    {
        IntPtr defView = IntPtr.Zero;

        IntPtr progman = FindWindow("Progman", null);
        if (progman != IntPtr.Zero)
        {
            defView = FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
        }

        if (defView == IntPtr.Zero)
        {
            EnumWindows((hWnd, _) =>
            {
                var sb = new StringBuilder(64);
                GetClassName(hWnd, sb, sb.Capacity);
                if (sb.ToString() == "WorkerW")
                {
                    IntPtr found = FindWindowEx(hWnd, IntPtr.Zero, "SHELLDLL_DefView", null);
                    if (found != IntPtr.Zero)
                    {
                        defView = found;
                        return false;
                    }
                }
                return true;
            }, IntPtr.Zero);
        }

        if (defView == IntPtr.Zero)
            return IntPtr.Zero;

        IntPtr listView = FindWindowEx(defView, IntPtr.Zero, "SysListView32", "FolderView");
        if (listView == IntPtr.Zero)
            listView = FindWindowEx(defView, IntPtr.Zero, "SysListView32", null);

        return listView;
    }

    public void SetIconsVisible(bool visible)
    {
        IntPtr listView = FindDesktopListView();
        if (listView == IntPtr.Zero)
            return;

        ShowWindow(listView, visible ? SW_SHOW : SW_HIDE);
    }

    public bool HasSelectedIcons()
    {
        IntPtr listView = FindDesktopListView();
        if (listView == IntPtr.Zero)
            return false;

        return SendMessage(listView, LVM_GETSELECTEDCOUNT, IntPtr.Zero, IntPtr.Zero).ToInt32() > 0;
    }

    public bool IsIconsCurrentlyVisible()
    {
        IntPtr listView = FindDesktopListView();
        return listView != IntPtr.Zero && IsWindowVisible(listView);
    }

    public static bool IsDesktopPoint(int x, int y)
    {
        IntPtr hWnd = WindowFromPoint(new POINT { X = x, Y = y });
        for (int i = 0; i < 8 && hWnd != IntPtr.Zero; i++)
        {
            var sb = new StringBuilder(128);
            int len = GetClassName(hWnd, sb, sb.Capacity);
            if (len > 0 && DesktopWindowClassifier.IsDesktopWindowClass(sb.ToString()))
                return true;

            hWnd = GetParent(hWnd);
        }
        return false;
    }

    public static void SetTaskbarAutoHide(bool autoHide)
    {
        IntPtr taskbar = FindWindow("Shell_TrayWnd", null);
        if (taskbar == IntPtr.Zero)
            return;

        var abd = new APPBARDATA
        {
            cbSize = (uint)Marshal.SizeOf<APPBARDATA>(),
            hWnd = taskbar,
            lParam = (IntPtr)(autoHide ? ABS_AUTOHIDE : ABS_ALWAYSONTOP)
        };
        SHAppBarMessage(ABM_SETSTATE, ref abd);
    }

    public static TimeSpan GetLastInputElapsed()
    {
        var lii = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf<LASTINPUTINFO>() };
        if (!GetLastInputInfo(ref lii))
            return TimeSpan.Zero;

        uint idleTicks = unchecked((uint)Environment.TickCount - lii.dwTime);
        return TimeSpan.FromMilliseconds(idleTicks);
    }
}
