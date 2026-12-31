using System.Windows.Media;

namespace StickyNotes;

public sealed record NoteColor(string Name, Color Paper, Color Ink, Color Accent)
{
    public bool Dark => Paper.R < 128;
}

public static class Palette
{
    public static readonly NoteColor[] All =
    [
        Make("Butter", 0xFFF3C4, 0x3D3521, 0xD9A514),
        Make("Peach", 0xFFE0CC, 0x42301F, 0xE0813F),
        Make("Rose", 0xFBDAE1, 0x43262E, 0xD65C7C),
        Make("Lilac", 0xE8DFFB, 0x322A47, 0x8A68D8),
        Make("Sky", 0xD6E9FC, 0x20324A, 0x3D87D6),
        Make("Mint", 0xD5F0E0, 0x1F3A2D, 0x2F9F6C),
        Make("Paper", 0xFBFAF7, 0x2B2B2A, 0x6F6E6A),
        Make("Graphite", 0x242526, 0xEDEDEB, 0xF0C64A),
    ];

    /// <summary>The note font, with both tick box characters from one font so that they are equally wide.</summary>
    public static readonly FontFamily TextFont = MakeFont();

    private static FontFamily MakeFont()
    {
        var font = new FontFamily();
        font.FamilyNames.Add(System.Windows.Markup.XmlLanguage.GetLanguage("en-us"), "Note text");
        font.FamilyMaps.Add(new FontFamilyMap { Unicode = "2610-2611", Target = "Segoe UI Symbol", Scale = 1.5 });
        font.FamilyMaps.Add(new FontFamilyMap { Target = "Segoe UI Variable Text, Segoe UI, Segoe UI Emoji, Segoe UI Symbol" });
        return font;
    }

    public static NoteColor Find(string name) => All.FirstOrDefault(c => c.Name == name) ?? All[0];

    private static NoteColor Make(string name, int paper, int ink, int accent) => new(name, Rgb(paper), Rgb(ink), Rgb(accent));
    private static Color Rgb(int v) => Color.FromRgb((byte)(v >> 16), (byte)(v >> 8), (byte)v);

    public static SolidColorBrush Brush(Color c, double opacity = 1)
    {
        var brush = new SolidColorBrush(c) { Opacity = opacity };
        brush.Freeze();
        return brush;
    }
}
