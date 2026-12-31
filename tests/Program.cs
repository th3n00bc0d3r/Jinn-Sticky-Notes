using StickyNotes.Core;

int failed = 0, passed = 0;
void Is<T>(string what, T actual, T expected)
{
    if (EqualityComparer<T>.Default.Equals(actual, expected)) { passed++; return; }
    failed++;
    Console.WriteLine($"FAIL {what}\n  expected: {expected}\n  actual:   {actual}");
}
string Do(string text, Edit? e) => e is { } x ? text.Remove(x.Start, x.Length).Insert(x.Start, x.Text) : "(none)";

// Checklist
Is("toggle on", Do("a\r\nb", Checklist.Toggle("a\r\nb", 4, 0)), "a\r\n☐ b");
Is("toggle on moves caret", Checklist.Toggle("ab", 1, 0).Caret, 3);
Is("toggle off", Do("☑ b", Checklist.Toggle("☑ b", 2, 0)), "b");
Is("toggle off caret stays in line", Checklist.Toggle("☐ b", 0, 0).Caret, 0);
Is("toggle empty note", Do("", Checklist.Toggle("", 0, 0)), "☐ ");
Is("toggle empty last line", Do("a\r\n", Checklist.Toggle("a\r\n", 3, 0)), "a\r\n☐ ");
Is("toggle empty middle line", Do("a\r\n\r\nb", Checklist.Toggle("a\r\n\r\nb", 3, 0)), "a\r\n☐ \r\nb");
Is("toggle several", Do("a\r\n\r\n☑ b", Checklist.Toggle("a\r\n\r\n☑ b", 0, 8)), "☐ a\r\n\r\n☑ b");
Is("toggle several off", Do("☐ a\r\n☑ b", Checklist.Toggle("☐ a\r\n☑ b", 0, 8)), "a\r\nb");
Is("tick", Do("☐ a", Checklist.Tick("☐ a", 0, 0)), "☑ a");
Is("untick", Do("☑ a", Checklist.Tick("☑ a", 0, 0)), "☐ a");
Is("enter continues", Do("☑ ab", Checklist.Enter("☑ ab", 4)), "☑ ab\r\n☐ ");
Is("enter ends list", Do("☐ a\r\n☐ ", Checklist.Enter("☐ a\r\n☐ ", 7)), "☐ a\r\n");
Is("enter in text", Checklist.Enter("ab", 1), null);
Is("backspace removes box", Do("☐ a", Checklist.Backspace("☐ a", 2)), "a");
Is("backspace elsewhere", Checklist.Backspace("☐ a", 3), null);

// Placement: two screens, the second one left of the first, with a taskbar of 48.
var main = new ScreenArea(@"\\.\DISPLAY1", true, 0, 0, 0, 0, 2048, 1104);
var left = new ScreenArea(@"\\.\DISPLAY2", false, -2048, 0, -2048, 0, 0, 1104);
ScreenArea[] both = [main, left];
var n = new Note();
Placement.Remember(n, both, -1900, 100, 300, 300);
Is("remembers left screen", (n.Screen, n.X, n.Y), (left.Name, 148, 100));
Is("same place again", Placement.Locate(n, both, 300, 300), (-1900, 100));
Is("unplugged: on main", Placement.Locate(n, [main], 300, 300), (148, 100));
Is("unplugged: home is kept", n.Screen, left.Name);
Is("plugged back: returns", Placement.Locate(n, both, 300, 300), (-1900, 100));
Is("screen moved to the right", Placement.Locate(n, [main, left with { OriginX = 2048, Left = 2048, Right = 4096 }], 300, 300), (2196, 100));
Is("smaller screen: pulled in", Placement.Locate(new Note { Screen = main.Name, X = 1900, Y = 1000 }, [main], 300, 300), (1748, 804));
Is("larger than screen: top left visible", Placement.Fit(main, 500, 500, 3000, 3000), (0, 0));
Is("new notes step aside", Placement.ForNew(main, [(1716, 32)], 300, 300, 32), (1684, 64));

// Store
string folder = Path.Combine(Path.GetTempPath(), "jinn-sticky-test-" + Guid.NewGuid());
try
{
    var store = new NoteStore(folder);
    Is("new store", store.IsNew, true);
    var keep = new Note { Text = "☐ milk · اردو · 🧞" };
    var gone = new Note { Text = "bye" };
    store.Add(keep); store.Add(gone); store.Save();
    store.Delete(gone);
    var empty = new Note(); store.Add(empty); store.Delete(empty);
    store.Save();
    store = new NoteStore(folder);
    Is("not new", store.IsNew, false);
    Is("text survives", store.Notes.Single().Text, keep.Text);
    Is("restore skips empty", store.RestoreLast()?.Text, "bye");
    Is("nothing left to restore", store.RestoreLast(), null);
    store.Save();
    File.WriteAllText(Path.Combine(folder, "notes.json"), "{ half a fi");
    store = new NoteStore(folder);
    Is("damaged file: backup used", store.Notes.Single().Text, keep.Text);
    Is("damaged file: copy kept", Directory.GetFiles(folder, "*.damaged-*").Length, 1);
    store.Save();
    Is("backup still good", File.ReadAllText(Path.Combine(folder, "notes.json.bak")).Contains("milk"), true);
    Is("saved again", new NoteStore(folder).Notes.Count, 1);
}
finally { Directory.Delete(folder, true); }

Console.WriteLine($"{passed} passed, {failed} failed");
return failed == 0 ? 0 : 1;
