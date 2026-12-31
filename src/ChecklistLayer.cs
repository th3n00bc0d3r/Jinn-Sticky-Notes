using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using StickyNotes.Core;

namespace StickyNotes;

/// <summary>Draws neat tick boxes over the box characters, and fades and strikes out finished lines.</summary>
public sealed class ChecklistLayer : FrameworkElement
{
    private TextBox? _box;
    private bool _queued;

    public ChecklistLayer() { IsHitTestVisible = false; ClipToBounds = true; }

    public NoteColor Color { get; set; } = Palette.All[0];

    public void Attach(TextBox box)
    {
        _box = box;
        box.TextChanged += (_, _) => Redraw();
        box.SizeChanged += (_, _) => Redraw();
        box.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, _) => Redraw()));
    }

    /// <summary>Redraws once the text box has laid out its lines.</summary>
    public void Redraw()
    {
        if (_queued) return;
        _queued = true;
        Dispatcher.BeginInvoke(() => { _queued = false; InvalidateVisual(); }, DispatcherPriority.Loaded);
    }

    /// <summary>The area of the tick box of the item starting at this position.</summary>
    public static Rect BoxArea(TextBox box, int lineStart)
    {
        Rect left = box.GetRectFromCharacterIndex(lineStart), right = box.GetRectFromCharacterIndex(lineStart, true);
        return left.IsEmpty || right.IsEmpty ? Rect.Empty : new Rect(left.X, left.Y, Math.Max(1, right.X - left.X), left.Height);
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (_box is not { IsLoaded: true } box || box.Text.Length == 0) return;
        // TextBox can count one line twice (GetCharacterIndexFromLineIndex), so this goes by characters instead.
        int top = box.GetCharacterIndexFromPoint(new Point(0, 1), true);
        if (top < 0) return;

        string text = box.Text;
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        Brush paper = Palette.Brush(Color.Paper), fade = Palette.Brush(Color.Paper, 0.55), accent = Palette.Brush(Color.Accent);
        var outline = new Pen(Palette.Brush(Color.Ink, 0.45), 1.3);
        var strike = new Pen(Palette.Brush(Color.Ink, 0.45), 1);
        var tick = new Pen(paper, 1.7) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };

        for (int start = Checklist.LineStart(text, top), next; start < text.Length; start = next)
        {
            int end = text.IndexOf('\n', start);
            next = end < 0 ? text.Length : end + 1;
            if (box.GetRectFromCharacterIndex(start).Top > box.ActualHeight) break;
            if (!Checklist.IsItem(text, start)) continue;
            bool done = Checklist.IsDone(text, start);
            if (done)
                foreach (Rect line in Lines(box, start + 2, start + text[start..next].TrimEnd().Length))
                {
                    dc.DrawRectangle(fade, null, line);
                    double y = Math.Round((line.Top + line.Height * 0.55) * dpi) / dpi;
                    dc.DrawLine(strike, new Point(line.Left, y), new Point(line.Right, y));
                }
            Rect area = BoxArea(box, start);
            if (area.IsEmpty) continue;
            dc.DrawRectangle(paper, null, area);
            double size = Math.Min(box.FontSize * 1.05, area.Height - 2);
            var square = new Rect(area.X + 1, area.Y + (area.Height - size) / 2, size, size);
            if (!done) { dc.DrawRoundedRectangle(null, outline, square, size * 0.28, size * 0.28); continue; }
            dc.DrawRoundedRectangle(accent, null, square, size * 0.28, size * 0.28);
            var mark = new StreamGeometry();
            using (var g = mark.Open())
            {
                g.BeginFigure(At(0.26, 0.52), false, false);
                g.LineTo(At(0.43, 0.69), true, true);
                g.LineTo(At(0.75, 0.33), true, true);
            }
            dc.DrawGeometry(null, tick, mark);

            Point At(double x, double y) => new(square.X + square.Width * x, square.Y + square.Height * y);
        }
    }

    /// <summary>The area of this text on each line it is wrapped over, in either writing direction.</summary>
    private static IEnumerable<Rect> Lines(TextBox box, int from, int to)
    {
        string text = box.Text;
        Rect line = Rect.Empty;
        for (int i = from; i < to; i++)
        {
            if (char.IsWhiteSpace(text[i])) continue; // the space where a line wraps can stick out
            Rect a = box.GetRectFromCharacterIndex(i), b = box.GetRectFromCharacterIndex(i, true);
            if (a.IsEmpty || b.IsEmpty) continue;
            if (a.Top > box.ActualHeight) break;
            var letter = new Rect(new Point(Math.Min(a.X, b.X), a.Top), new Point(Math.Max(a.X, b.X), a.Bottom));
            if (!line.IsEmpty && Math.Abs(letter.Top - line.Top) > 1) { yield return line; line = Rect.Empty; }
            line.Union(letter);
        }
        if (!line.IsEmpty) yield return line;
    }
}
