using StickyNotes.Core;
using Forms = System.Windows.Forms;

namespace StickyNotes;

internal static class Screens
{
    public static List<ScreenArea> All() => [.. Forms.Screen.AllScreens.Select(Area)];
    public static ScreenArea AtPointer() => Area(Forms.Screen.FromPoint(Forms.Cursor.Position));
    public static ScreenArea Of(NoteWindow window) => Area(Forms.Screen.FromHandle(window.Handle));

    public static double Scale(ScreenArea s)
    {
        IntPtr monitor = Native.MonitorFromPoint(new Native.Point { X = s.OriginX, Y = s.OriginY }, 2);
        return Native.GetDpiForMonitor(monitor, 0, out uint dpi, out _) == 0 ? dpi / 96.0 : 1;
    }

    private static ScreenArea Area(Forms.Screen s) => new(s.DeviceName, s.Primary, s.Bounds.X, s.Bounds.Y,
        s.WorkingArea.Left, s.WorkingArea.Top, s.WorkingArea.Right, s.WorkingArea.Bottom);
}
