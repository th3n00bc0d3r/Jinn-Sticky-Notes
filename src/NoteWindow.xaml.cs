using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using StickyNotes.Core;

namespace StickyNotes;

public partial class NoteWindow : Window
{
    private const double Shadow = 14, Grip = 7; // Shadow is the margin around the card
    private readonly App _app;
    private Native.Rect _before;

    public NoteWindow(App app, Note note)
    {
        _app = app;
        Note = note;
        InitializeComponent();
        (Width, Height) = (Math.Max(MinWidth, note.Width), Math.Max(MinHeight, note.Height));
        Body.FontFamily = Palette.TextFont;
        Body.Text = note.Text;
        Body.IsUndoEnabled = false; // so Ctrl+Z cannot undo the loading of the note
        Body.IsUndoEnabled = true;
        Boxes.Attach(Body);
        foreach (NoteColor c in Palette.All) Swatches.Children.Add(Swatch(c));
        ApplyLook();

        AddButton.Click += (_, _) => _app.NewNote(this);
        DeleteButton.Click += (_, _) => _app.Delete(this);
        ListButton.Click += (_, _) => { Apply(Checklist.Toggle(Body.Text, Body.SelectionStart, Body.SelectionLength)); FocusText(); };
        ColorButton.Click += (_, _) => Colors.IsOpen = true;
        PinButton.Click += (_, _) => { Note.Pinned = !Note.Pinned; ApplyLook(); UpdateLayer(); _app.SaveSoon(); };
        Header.MouseLeftButtonDown += (_, _) => { if (Mouse.LeftButton == MouseButtonState.Pressed) DragMove(); };

        Body.TextChanged += (_, _) => { Note.Text = Body.Text; ShowHint(); _app.SaveSoon(); };
        Body.PreviewMouseLeftButtonDown += TickClicked;
        Body.PreviewMouseMove += (_, e) => Body.Cursor = ItemAt(e.GetPosition(Body)) >= 0 ? Cursors.Hand : null;
        PreviewKeyDown += OnKey;
        PreviewMouseWheel += (_, e) =>
        {
            if (Keyboard.Modifiers != ModifierKeys.Control) return;
            Note.FontSize = Math.Clamp(Note.FontSize + Math.Sign(e.Delta), 11, 32);
            e.Handled = true;
            ApplyLook();
            _app.SaveSoon();
        };

        MouseEnter += (_, _) => ShowTools();
        MouseLeave += (_, _) => ShowTools();
        Colors.Closed += (_, _) => ShowTools();
        Activated += (_, _) => { UpdateLayer(); ShowTools(); };
        Deactivated += (_, _) => ShowTools();
    }

    public Note Note { get; }
    public IntPtr Handle { get; private set; }
    internal Native.Rect Pixels { get { Native.GetWindowRect(Handle, out var r); return r; } }

    public void FocusText()
    {
        Activate();
        Body.Focus();
    }

    // --- Look ---

    private void ApplyLook()
    {
        NoteColor c = Palette.Find(Note.Color);
        Foreground = Palette.Brush(c.Ink);
        Card.Background = Shade.Background = Palette.Brush(c.Paper);
        Card.BorderBrush = Palette.Brush(c.Ink, c.Dark ? 0.14 : 0.07);
        Body.Foreground = Body.CaretBrush = Hint.Foreground = Foreground;
        Body.SelectionBrush = Palette.Brush(c.Accent);
        Body.FontSize = Hint.FontSize = Note.FontSize;
        TextBlock.SetLineHeight(Body, Math.Round(Note.FontSize * 1.55));
        PinButton.Content = Note.Pinned ? "\uE841" : "\uE718";
        PinButton.ToolTip = Note.Pinned ? "Unpin: keep on the desktop" : "Pin: keep above other windows";
        AutomationProperties.SetName(PinButton, Note.Pinned ? "Unpin" : "Pin");
        Boxes.Color = c;
        Boxes.Redraw();
        ShowHint();
        ShowTools();
    }

    private void ShowHint() => Hint.Visibility = Body.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>Buttons only show while the note is in use. The pin stays when it is on.</summary>
    private void ShowTools()
    {
        bool show = IsMouseOver || IsActive || Colors.IsOpen;
        Fade(Tools, show);
        Fade(AddButton, show);
        Fade(PinButton, show || Note.Pinned);

        static void Fade(UIElement e, bool show) =>
            e.BeginAnimation(OpacityProperty, new DoubleAnimation(show ? 1 : 0, TimeSpan.FromMilliseconds(show ? 120 : 220)));
    }

    private Button Swatch(NoteColor c)
    {
        var dot = new Border
        {
            Width = 24, Height = 24, CornerRadius = new CornerRadius(12), Background = Palette.Brush(c.Paper),
            BorderBrush = Palette.Brush(c.Accent, 0.55), BorderThickness = new Thickness(1.2),
        };
        var template = new ControlTemplate(typeof(Button)) { VisualTree = new FrameworkElementFactory(typeof(ContentPresenter)) };
        var button = new Button { Content = dot, Template = template, Margin = new Thickness(4), Cursor = Cursors.Hand, ToolTip = c.Name, Focusable = false };
        AutomationProperties.SetName(button, c.Name);
        button.Click += (_, _) => { Note.Color = c.Name; Colors.IsOpen = false; ApplyLook(); _app.SaveSoon(); };
        return button;
    }

    // --- Writing ---

    private void OnKey(object sender, KeyEventArgs e)
    {
        bool control = Keyboard.Modifiers == ModifierKeys.Control;
        Edit? edit = null;
        if (control && e.Key == Key.N) { _app.NewNote(this); e.Handled = true; }
        else if (control && e.Key == Key.T) edit = Checklist.Toggle(Body.Text, Body.SelectionStart, Body.SelectionLength);
        else if (Keyboard.Modifiers == ModifierKeys.None && Body.SelectionLength == 0)
            edit = e.Key switch
            {
                Key.Enter => Checklist.Enter(Body.Text, Body.CaretIndex),
                Key.Back => Checklist.Backspace(Body.Text, Body.CaretIndex),
                _ => null,
            };
        if (edit is not { } change) return;
        Apply(change);
        e.Handled = true;
    }

    /// <summary>Changes the text the way typing does, so Ctrl+Z works.</summary>
    private void Apply(Edit e)
    {
        Body.Select(e.Start, e.Length);
        Body.SelectedText = e.Text;
        Body.Select(Math.Min(e.Caret, Body.Text.Length), 0);
    }

    private void TickClicked(object sender, MouseButtonEventArgs e)
    {
        int start = ItemAt(e.GetPosition(Body));
        if (start < 0) return;
        Apply(Checklist.Tick(Body.Text, start, Body.CaretIndex));
        e.Handled = true;
    }

    /// <summary>The start of the checklist item whose box is at this point, or -1.</summary>
    private int ItemAt(Point p)
    {
        int index = Body.GetCharacterIndexFromPoint(p, true);
        if (index < 0) return -1;
        int start = Checklist.LineStart(Body.Text, index);
        return Checklist.IsItem(Body.Text, start) && ChecklistLayer.BoxArea(Body, start).Contains(p) ? start : -1;
    }

    // --- Place on the desktop ---

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        Handle = new WindowInteropHelper(this).Handle;
        // A tool window is in neither the taskbar nor Alt+Tab.
        Native.SetWindowLongPtr(Handle, Native.GwlExStyle, Native.GetWindowLongPtr(Handle, Native.GwlExStyle) | Native.WsExToolWindow);
        HwndSource.FromHwnd(Handle)!.AddHook(WndProc);
        // Windows only resizes windows that have a sizing frame. WM_NCCALCSIZE below keeps that frame invisible.
        Native.SetWindowLongPtr(Handle, Native.GwlStyle, Native.GetWindowLongPtr(Handle, Native.GwlStyle) | Native.WsThickFrame);
        Native.SetWindowPos(Handle, 0, 0, 0, 0, 0, Native.SwpNoSize | Native.SwpNoMove | Native.SwpNoZOrder | Native.SwpNoActivate | Native.SwpFrameChanged);
        Place();
        UpdateLayer();
    }

    /// <summary>Puts the note on its screen, in pixels, because screens can have different scaling.</summary>
    public void Place()
    {
        var screens = Screens.All();
        if (screens.Count == 0) return;
        // The first move can change the scaling and with it the size, so the second one places it exactly.
        for (int i = 0; i < 2; i++)
        {
            Native.Rect r = Pixels;
            (int x, int y) = Placement.Locate(Note, screens, r.Right - r.Left, r.Bottom - r.Top);
            Native.SetWindowPos(Handle, 0, x, y, 0, 0, Native.SwpNoSize | Native.SwpNoZOrder | Native.SwpNoActivate);
        }
    }

    private bool OnDesktop => !Note.Pinned && !_app.InUse && !_app.DesktopShown;

    /// <summary>Pinned: above everything. In use: in front. Otherwise: on the desktop, behind all windows.</summary>
    public void UpdateLayer()
    {
        if (Handle == 0) return;
        if (Note.Pinned || (_app.DesktopShown && !_app.InUse)) Move(Native.TopMost);
        else
        {
            Move(Native.NoTopMost);
            Move(OnDesktop ? Native.Bottom : Native.Top);
        }

        void Move(IntPtr after) => Native.SetWindowPos(Handle, after, 0, 0, 0, 0, Native.SwpNoSize | Native.SwpNoMove | Native.SwpNoActivate);
    }

    private IntPtr WndProc(IntPtr window, int message, IntPtr w, IntPtr l, ref bool handled)
    {
        switch (message)
        {
            case Native.WmWindowPosChanging when OnDesktop:
                var position = Marshal.PtrToStructure<Native.WindowPos>(l);
                if ((position.Flags & Native.SwpNoZOrder) != 0 || position.InsertAfter == Native.NoTopMost) break;
                position.InsertAfter = Native.Bottom;
                Marshal.StructureToPtr(position, l, false);
                break;
            case Native.WmNcCalcSize when w != 0:
                handled = true;
                break;
            case Native.WmNcHitTest:
                int edge = EdgeAt(PointFromScreen(new Point((short)(l.ToInt64() & 0xFFFF), (short)((l.ToInt64() >> 16) & 0xFFFF))));
                if (edge == 0) break;
                handled = true;
                return edge;
            case Native.WmEnterSizeMove:
                _before = Pixels;
                break;
            case Native.WmExitSizeMove:
                Native.Rect r = Pixels;
                if (r.Equals(_before)) break; // only a click: a note that is away from its own screen keeps its home
                Placement.Remember(Note, Screens.All(), r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
                (Note.Width, Note.Height) = (ActualWidth, ActualHeight);
                _app.SaveSoon();
                break;
        }
        return 0;
    }

    /// <summary>The Windows code for the edge or corner of the card at this point, for resizing. 0: none.</summary>
    private int EdgeAt(Point p)
    {
        double left = p.X - Shadow, top = p.Y - Shadow, right = ActualWidth - Shadow - p.X, bottom = ActualHeight - Shadow - p.Y;
        if (left < 0 || top < 0 || right < 0 || bottom < 0) return 0;
        const double corner = Grip * 2;
        if (right < corner && bottom < corner) return 17;
        if (left < corner && bottom < corner) return 16;
        if (left < Grip && top < Grip) return 13;
        if (right < Grip && top < Grip) return 14;
        return left < Grip ? 10 : right < Grip ? 11 : top < Grip - 2 ? 12 : bottom < Grip ? 15 : 0;
    }
}
