using System.Drawing;
using System.Windows.Forms;

namespace DesktopIconManager.Services;

/// <summary>
/// Hosts the application in the Windows notification area with show/hide/settings/exit actions.
/// </summary>
public sealed class TrayService : IDisposable
{
    private readonly BoxManager _boxManager;
    private readonly Action _openSettings;
    private readonly Action _exit;
    private NotifyIcon? _notifyIcon;

    public TrayService(BoxManager boxManager, Action openSettings, Action exit)
    {
        _boxManager = boxManager;
        _openSettings = openSettings;
        _exit = exit;
    }

    public void Initialize()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Show Desktop Boxes", null, (_, _) => Safe(() => _boxManager.SetVisible(true)));
        menu.Items.Add("Hide Desktop Boxes", null, (_, _) => Safe(() => _boxManager.SetVisible(false)));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("New Box", null, (_, _) => Safe(() => _boxManager.CreateBox()));
        menu.Items.Add("Settings...", null, (_, _) => Safe(_openSettings));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => Safe(_exit));

        _notifyIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "Desktop Icon Manager",
            Visible = true,
            ContextMenuStrip = menu
        };

        _notifyIcon.DoubleClick += (_, _) => Safe(() => _boxManager.SetVisible(true));
    }

    private static void Safe(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Desktop Icon Manager", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public void Dispose()
    {
        if (_notifyIcon is null)
        {
            return;
        }

        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _notifyIcon = null;
    }
}
