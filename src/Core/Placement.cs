namespace StickyNotes.Core;

/// <summary>A screen in pixels: its top left corner, and the part not covered by the taskbar.</summary>
public sealed record ScreenArea(string Name, bool Primary, int OriginX, int OriginY, int Left, int Top, int Right, int Bottom)
{
    public bool Contains(int x, int y) => x >= Left && x < Right && y >= Top && y < Bottom;
}

public static class Placement
{
    /// <summary>Where to show a note now. Uses the primary screen while the note's own screen is unplugged.</summary>
    public static (int X, int Y) Locate(Note note, IReadOnlyList<ScreenArea> screens, int width, int height)
    {
        ScreenArea s = screens.FirstOrDefault(s => s.Name == note.Screen) ?? screens.FirstOrDefault(s => s.Primary) ?? screens[0];
        return Fit(s, s.OriginX + note.X, s.OriginY + note.Y, width, height);
    }

    public static (int X, int Y) Fit(ScreenArea s, int x, int y, int width, int height) =>
        (Math.Max(s.Left, Math.Min(x, s.Right - width)), Math.Max(s.Top, Math.Min(y, s.Bottom - height)));

    /// <summary>Remembers a position as "this far into that screen", judged by the middle of the note.</summary>
    public static void Remember(Note note, IReadOnlyList<ScreenArea> screens, int x, int y, int width, int height)
    {
        int cx = x + width / 2, cy = y + height / 2;
        ScreenArea s = screens.MinBy(s => Gap(cx, s.Left, s.Right) + Gap(cy, s.Top, s.Bottom))!;
        (note.Screen, note.X, note.Y) = (s.Name, x - s.OriginX, y - s.OriginY);

        static long Gap(int v, int from, int to) => v < from ? from - v : v >= to ? v - to + 1 : 0;
    }

    /// <summary>A free spot for a new note: top right of the screen, stepping down and left past notes already there.</summary>
    public static (int X, int Y) ForNew(ScreenArea s, IEnumerable<(int X, int Y)> taken, int width, int height, int step)
    {
        var others = taken.ToList();
        int x = s.Right - width - step, y = s.Top + step;
        for (int i = 0; i < 40 && others.Any(o => Math.Abs(o.X - x) < step / 2 && Math.Abs(o.Y - y) < step / 2); i++)
            (x, y) = (x - step, y + step);
        return Fit(s, x, y, width, height);
    }
}
