namespace StickyNotes.Core;

public sealed class Note
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Text { get; set; } = "";
    public string Color { get; set; } = "Butter";
    public bool Pinned { get; set; }
    public double FontSize { get; set; } = 14;

    /// <summary>Window size in device independent units, so it looks the same on every screen.</summary>
    public double Width { get; set; } = 288;
    public double Height { get; set; } = 268;

    /// <summary>The screen this note belongs to. Kept while that screen is unplugged, so the note can return.</summary>
    public string? Screen { get; set; }
    /// <summary>Distance in pixels from the top left of that screen.</summary>
    public int X { get; set; }
    public int Y { get; set; }
}
