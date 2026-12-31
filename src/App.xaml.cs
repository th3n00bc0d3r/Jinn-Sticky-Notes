using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using StickyNotes.Core;
using Forms = System.Windows.Forms;

namespace StickyNotes;

public partial class App : Application
{
    // A custom folder is used for testing, and gets its own single instance.
    private static readonly string? CustomFolder = Environment.GetEnvironmentVariable("JINN_STICKY_DATA");
    private static readonly string InstanceName = "JinnStickyNotes.SingleInstance" + CustomFolder?.Replace('\\', '/');
    private static readonly string Folder = CustomFolder
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Jinn Widgets", "Sticky Notes");

    private readonly List<NoteWindow> _windows = [];
    private readonly DispatcherTimer _save = new() { Interval = TimeSpan.FromMilliseconds(600) };
    private readonly DispatcherTimer _place = new() { Interval = TimeSpan.FromMilliseconds(1200) };
    private readonly Native.WinEventProc _onForeground;
    private Mutex? _single;
    private EventWaitHandle? _showSignal, _quitSignal;
    private Forms.NotifyIcon? _tray;
    private NoteStore _store = null!;
    private IntPtr _foregroundHook;
    private bool _lifted, _saveFailed;
    private DateTime _lowered;

    public App() => _onForeground = (_, _, window, _, _, _, _) => OnForeground(window);

    /// <summary>One of our windows has the focus, so notes may be in front of other windows.</summary>
    public bool InUse { get; private set; }
    /// <summary>Windows is showing the desktop (Win+D). Notes belong to the desktop, so they stay visible.</summary>
    public bool DesktopShown { get; private set; }
    public bool NotesHidden { get; private set; }
    public bool HasDeleted => _store.HasDeleted;
    public int NoteCount => _windows.Count;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args.Contains("--quit")) // used by the installer
        {
            if (EventWaitHandle.TryOpenExisting(InstanceName + ".Quit", out var running)) running.Set();
            Shutdown();
            return;
        }
        _single = new Mutex(true, InstanceName, out bool first);
        _showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, InstanceName + ".Show");
        if (!first) { _showSignal.Set(); Shutdown(); return; }
        _quitSignal = new EventWaitHandle(false, EventResetMode.AutoReset, InstanceName + ".Quit");

        try { _store = new NoteStore(Folder); }
        catch (Exception x)
        {
            // Starting empty here could later overwrite notes that are only out of reach for a moment.
            MessageBox.Show($"Your notes could not be opened, so nothing was changed.\n\n{x.Message}", "Jinn Sticky Notes", MessageBoxButton.OK, MessageBoxImage.Warning);
            Shutdown();
            return;
        }
        ThreadPool.RegisterWaitForSingleObject(_showSignal, (_, _) => Dispatcher.BeginInvoke(BringToFront), null, -1, false);
        ThreadPool.RegisterWaitForSingleObject(_quitSignal, (_, _) => Dispatcher.BeginInvoke(Shutdown), null, -1, true);

        _save.Tick += (_, _) => SaveNow();
        _place.Tick += (_, _) => { _place.Stop(); foreach (NoteWindow w in _windows) w.Place(); };
        SystemEvents.DisplaySettingsChanged += OnScreensChanged;
        Activated += (_, _) => InUse = true;
        Deactivated += (_, _) =>
        {
            InUse = false;
            if (_lifted) _lowered = DateTime.UtcNow;
            _lifted = false;
            foreach (NoteWindow w in _windows) w.UpdateLayer();
        };
        SessionEnding += (_, _) => SaveNow();

        using (var icon = GetResourceStream(new Uri("pack://application:,,,/app.ico")).Stream)
            _tray = new Forms.NotifyIcon { Icon = new System.Drawing.Icon(icon, Forms.SystemInformation.SmallIconSize), Text = "Jinn Sticky Notes", Visible = true };
        _tray.MouseUp += (_, m) =>
        {
            if (m.Button == Forms.MouseButtons.Left) TrayClicked();
            if (m.Button == Forms.MouseButtons.Right) TrayMenu.Open(this);
        };
        _tray.BalloonTipClicked += (_, _) => BringToFront();
        _ = TrayVisibility.ShowByClockAsync();

        if (_store.IsNew) Welcome();
        foreach (Note note in _store.Notes) Open(note);
        _foregroundHook = Native.SetWinEventHook(3, 3, 0, _onForeground, 0, 0, 0); // EVENT_SYSTEM_FOREGROUND
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_foregroundHook != 0) Native.UnhookWinEvent(_foregroundHook);
        SystemEvents.DisplaySettingsChanged -= OnScreensChanged;
        if (_save.IsEnabled) SaveNow();
        _tray?.Dispose();
        base.OnExit(e);
    }

    // --- Notes ---

    /// <summary>Adds a note next to the given one, or on the screen with the mouse pointer.</summary>
    public void NewNote(NoteWindow? beside = null)
    {
        var note = new Note { Color = beside?.Note.Color ?? _store.Notes.LastOrDefault()?.Color ?? Palette.All[0].Name };
        ScreenArea screen = beside is null ? Screens.AtPointer() : Screens.Of(beside);
        PutOn(note, screen);
        _store.Add(note);
        ShowNotes(true);
        Open(note).FocusText();
        SaveSoon();
    }

    public void Delete(NoteWindow window)
    {
        _windows.Remove(window);
        _store.Delete(window.Note);
        window.Close();
        SaveNow();
    }

    public void RestoreDeleted()
    {
        if (_store.RestoreLast() is not { } note) return;
        ShowNotes(true);
        Open(note).FocusText();
        SaveSoon();
    }

    private NoteWindow Open(Note note)
    {
        var window = new NoteWindow(this, note);
        _windows.Add(window);
        window.Show();
        return window;
    }

    private void PutOn(Note note, ScreenArea screen)
    {
        double scale = Screens.Scale(screen);
        int width = (int)(note.Width * scale), height = (int)(note.Height * scale);
        var taken = _windows.Select(w => w.Pixels).Select(r => (r.Left, r.Top));
        (int x, int y) = Placement.ForNew(screen, taken, width, height, (int)(28 * scale));
        Placement.Remember(note, [screen], x, y, width, height);
    }

    private void Welcome()
    {
        var note = new Note
        {
            Text = "Welcome 👋\r\n\r\n" + Checklist.Done + "Open Jinn Sticky Notes\r\n" + Checklist.Open + "Click here and type\r\n"
                 + Checklist.Open + "Point at this note to see its buttons\r\n" + Checklist.Open + "Drag it by the top to any screen",
        };
        PutOn(note, Screens.All().First(s => s.Primary));
        _store.Add(note);
        SaveSoon();
    }

    // --- Showing and hiding ---

    private void TrayClicked()
    {
        // Clicking the icon already took the focus away and lowered the notes: then this click means "put them back".
        if (!NotesHidden && DateTime.UtcNow - _lowered < TimeSpan.FromMilliseconds(600)) { _lowered = default; return; }
        BringToFront();
    }

    public void BringToFront()
    {
        ShowNotes(true);
        if (_windows.Count == 0) { NewNote(); return; }
        _lifted = true;
        InUse = true;
        foreach (NoteWindow w in _windows) w.UpdateLayer();
        _windows[^1].Activate();
    }

    public void ShowNotes(bool show)
    {
        NotesHidden = !show;
        foreach (NoteWindow w in _windows)
        {
            if (show && !w.IsVisible) { w.Show(); w.UpdateLayer(); }
            else if (!show) w.Hide();
        }
    }

    private void OnForeground(IntPtr window)
    {
        bool shown = Native.IsDesktop(window) && _windows.FirstOrDefault(w => w.IsVisible && !w.Note.Pinned) is { } note
            && (DesktopShown || Native.DesktopIsAbove(note.Handle));
        if (shown == DesktopShown || (InUse && DesktopShown)) return;
        DesktopShown = shown;
        foreach (NoteWindow w in _windows) w.UpdateLayer();
    }

    private void OnScreensChanged(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(() => { _place.Stop(); _place.Start(); }); // after Windows has moved things around itself

    // --- Saving ---

    public void SaveSoon() { _save.Stop(); _save.Start(); }

    private void SaveNow()
    {
        _save.Stop();
        try { _store.Save(); _saveFailed = false; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            if (!_saveFailed) _tray?.ShowBalloonTip(8000, "Your notes could not be saved", e.Message + " Trying again.", Forms.ToolTipIcon.Warning);
            _saveFailed = true;
            _save.Start();
        }
    }
}
