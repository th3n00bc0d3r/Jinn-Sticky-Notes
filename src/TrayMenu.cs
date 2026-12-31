using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;

namespace StickyNotes;

/// <summary>The right-click menu of the tray icon, drawn in the Windows 11 style.</summary>
internal static class TrayMenu
{
    /// <summary>Opens the menu at the mouse pointer.</summary>
    public static void Open(App app)
    {
        // A tray icon has no window, and a menu only closes on an outside click if its app has focus.
        // So give focus to an invisible owner first; changing focus after opening would close the menu.
        var owner = new Window
        {
            WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, AllowsTransparency = true, Opacity = 0,
            Width = 1, Height = 1, Left = -10000, Top = -10000, ShowInTaskbar = false, Title = "Jinn Sticky Notes menu",
        };
        owner.Show();
        Native.SetForegroundWindow(new WindowInteropHelper(owner).Handle);

        var menu = new ContextMenu { MinWidth = 230, StaysOpen = false };
        menu.Items.Add(Item("New note", () => app.NewNote(), "\uE710"));
        menu.Items.Add(new Separator());
        if (app.NoteCount > 0)
        {
            menu.Items.Add(Item("Bring notes to front", app.BringToFront, "\uE8A7"));
            menu.Items.Add(app.NotesHidden ? Item("Show notes", () => app.ShowNotes(true), "\uE7B3") : Item("Hide notes", () => app.ShowNotes(false), "\uED1A"));
        }
        MenuItem restore = Item("Restore deleted note", app.RestoreDeleted, "\uE7A7");
        restore.IsEnabled = app.HasDeleted;
        menu.Items.Add(restore);
        menu.Items.Add(new Separator());
        var startup = new MenuItem { Header = "Start with Windows", IsCheckable = true, IsChecked = Startup.Enabled };
        startup.Click += (_, _) => Startup.Enabled = startup.IsChecked;
        menu.Items.Add(startup);
        menu.Items.Add(Item("Quit", app.Shutdown, "\uE7E8"));

        menu.PlacementTarget = owner;
        menu.Placement = PlacementMode.MousePoint;
        menu.Closed += (_, _) => owner.Close();
        menu.IsOpen = true;
    }

    private static MenuItem Item(string text, Action click, string glyph)
    {
        var item = new MenuItem
        {
            Header = text,
            Icon = new TextBlock { Text = glyph, FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 14 },
        };
        item.Click += (_, _) => click();
        return item;
    }
}
