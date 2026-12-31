using System.Runtime.InteropServices;
using System.Text;

namespace StickyNotes;

internal static class Native
{
    public const int GwlStyle = -16, GwlExStyle = -20, WmWindowPosChanging = 0x46, WmNcCalcSize = 0x83, WmNcHitTest = 0x84, WmEnterSizeMove = 0x231, WmExitSizeMove = 0x232;
    public const uint SwpNoSize = 1, SwpNoMove = 2, SwpNoZOrder = 4, SwpNoActivate = 0x10, SwpFrameChanged = 0x20;
    public static readonly IntPtr WsExToolWindow = 0x80, WsThickFrame = 0x40000, Top = 0, Bottom = 1, TopMost = -1, NoTopMost = -2;

    [StructLayout(LayoutKind.Sequential)] public struct Point { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    public struct WindowPos { public IntPtr Hwnd, InsertAfter; public int X, Y, Cx, Cy; public uint Flags; }

    public delegate void WinEventProc(IntPtr hook, uint type, IntPtr window, int obj, int child, uint thread, uint time);

    /// <summary>True for the window that holds the wallpaper and desktop icons.</summary>
    public static bool IsDesktop(IntPtr window)
    {
        var name = new StringBuilder(32);
        GetClassName(window, name, name.Capacity);
        return name.ToString() is "Progman" or "WorkerW";
    }

    /// <summary>True when a visible desktop window is in front of this one, as happens after Win+D.</summary>
    public static bool DesktopIsAbove(IntPtr window)
    {
        for (IntPtr w = GetWindow(window, 3); w != 0; w = GetWindow(w, 3)) // GW_HWNDPREV: the next one in front
            if (IsWindowVisible(w) && IsDesktop(w)) return true;
        return false;
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] public static extern IntPtr GetWindowLongPtr(IntPtr window, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] public static extern IntPtr SetWindowLongPtr(IntPtr window, int index, IntPtr value);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr window, out Rect rect);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr window, uint command);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr window, StringBuilder name, int size);
    [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(Point point, uint flags);
    [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint x, out uint y);
    [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint from, uint to, IntPtr module, WinEventProc callback, uint process, uint thread, uint flags);
    [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr hook);
}
