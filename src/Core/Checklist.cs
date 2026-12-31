namespace StickyNotes.Core;

/// <summary>Replace Length characters at Start with Text, then put the caret at Caret.</summary>
public readonly record struct Edit(int Start, int Length, string Text, int Caret);

/// <summary>Checklist lines are plain text that starts with a box, so notes stay readable anywhere.</summary>
public static class Checklist
{
    public const string Open = "\u2610 ", Done = "\u2611 ";

    public static int LineStart(string text, int index) => index <= 0 ? 0 : text.LastIndexOf('\n', index - 1) + 1;

    public static bool IsItem(string text, int lineStart) =>
        string.CompareOrdinal(text, lineStart, Open, 0, 2) == 0 || IsDone(text, lineStart);

    public static bool IsDone(string text, int lineStart) => string.CompareOrdinal(text, lineStart, Done, 0, 2) == 0;

    private static int LineEnd(string text, int index)
    {
        int end = text.IndexOf('\n', index);
        if (end < 0) return text.Length;
        return end > index && text[end - 1] == '\r' ? end - 1 : end;
    }

    /// <summary>Ticks or unticks the item that starts at this position.</summary>
    public static Edit Tick(string text, int lineStart, int caret) =>
        new(lineStart, 1, IsDone(text, lineStart) ? Open[..1] : Done[..1], caret);

    /// <summary>Turns the selected lines into checklist items, or back into text when they all are.</summary>
    public static Edit Toggle(string text, int start, int length)
    {
        int from = LineStart(text, start), to = LineEnd(text, start + length);
        if (to < from) to = from;
        string[] lines = text[from..to].Split('\n');
        bool one = lines.Length == 1;
        bool remove = lines.All(l => IsItem(l, 0) || (!one && string.IsNullOrWhiteSpace(l))) && lines.Any(l => IsItem(l, 0));
        string result = string.Join('\n', lines.Select(l =>
            remove ? (IsItem(l, 0) ? l[2..] : l)
            : IsItem(l, 0) || (!one && string.IsNullOrWhiteSpace(l)) ? l
            : Open + l));
        int caret = one ? Math.Max(from, start + result.Length - (to - from)) : from + result.Length;
        return new(from, to - from, result, caret);
    }

    /// <summary>Enter in an item starts the next one; in an empty item it ends the list. Null: an ordinary Enter.</summary>
    public static Edit? Enter(string text, int caret)
    {
        int start = LineStart(text, caret);
        if (!IsItem(text, start) || caret < start + 2) return null;
        if (LineEnd(text, start) == start + 2) return new(start, 2, "", start);
        string added = "\r\n" + Open;
        return new(caret, 0, added, caret + added.Length);
    }

    /// <summary>Backspace right after a box removes the whole box.</summary>
    public static Edit? Backspace(string text, int caret)
    {
        int start = LineStart(text, caret);
        return caret == start + 2 && IsItem(text, start) ? new(start, 2, "", start) : null;
    }
}
