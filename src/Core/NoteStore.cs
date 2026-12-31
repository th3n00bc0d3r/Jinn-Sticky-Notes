using System.IO;
using System.Text.Json;

namespace StickyNotes.Core;

/// <summary>All notes, kept in one readable JSON file with a backup of the previous save.</summary>
public sealed class NoteStore
{
    private const int KeepDeleted = 30;
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private readonly string _file;
    private Data _data = new();

    private sealed class Data
    {
        public List<Note> Notes { get; set; } = [];
        public List<Note> Deleted { get; set; } = [];
    }

    public NoteStore(string folder)
    {
        Directory.CreateDirectory(folder);
        _file = Path.Combine(folder, "notes.json");
        IsNew = !File.Exists(_file) && !File.Exists(_file + ".bak");
        if (IsNew) return;
        if (Read(_file) is { } main) { _data = main; return; }
        // Never overwrite a file that could not be read: it may be repairable by hand.
        if (File.Exists(_file)) File.Copy(_file, $"{_file}.damaged-{DateTime.Now:yyyyMMdd-HHmmss}", true);
        if (Read(_file + ".bak") is { } backup) _data = backup;
    }

    public bool IsNew { get; }
    public IReadOnlyList<Note> Notes => _data.Notes;
    public bool HasDeleted => _data.Deleted.Count > 0;

    public void Add(Note note) => _data.Notes.Add(note);

    /// <summary>Empty notes are gone at once; others can be restored.</summary>
    public void Delete(Note note)
    {
        _data.Notes.Remove(note);
        if (string.IsNullOrWhiteSpace(note.Text)) return;
        _data.Deleted.Add(note);
        if (_data.Deleted.Count > KeepDeleted) _data.Deleted.RemoveAt(0);
    }

    public Note? RestoreLast()
    {
        if (_data.Deleted.Count == 0) return null;
        Note note = _data.Deleted[^1];
        _data.Deleted.RemoveAt(_data.Deleted.Count - 1);
        _data.Notes.Add(note);
        return note;
    }

    /// <summary>Writes a new file first and then swaps it in, so a power cut cannot leave half a file.</summary>
    public void Save()
    {
        string next = _file + ".new";
        using (var stream = new FileStream(next, FileMode.Create, FileAccess.Write))
        {
            JsonSerializer.Serialize(stream, _data, Json);
            stream.Flush(flushToDisk: true);
        }
        // Do not replace a good backup with a damaged file.
        if (Read(_file) is not null) File.Replace(next, _file, _file + ".bak");
        else File.Move(next, _file, overwrite: true);
    }

    private static Data? Read(string file)
    {
        try
        {
            var data = File.Exists(file) ? JsonSerializer.Deserialize<Data>(File.ReadAllText(file)) : null;
            return data is { Notes: not null, Deleted: not null } ? data : null;
        }
        catch (JsonException) { return null; }
    }
}
