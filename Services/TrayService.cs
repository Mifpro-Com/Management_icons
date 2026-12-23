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
    private ToolStripMenuItem? _showItem;
    private ToolStripMenuItem? _hideItem;

    public TrayService(BoxManager boxManager, Action openSettings, Action exit)
    {
        _boxManager = boxManager;
        _openSettings = openSettings;
        _exit = exit;
    }

    public void Initialize()
    {
        var menu = new ContextMenuStrip();

        var versionHeader = new ToolStripMenuItem($"Desktop Icon Manager v{AppVersion.Current}")
        {
            Enabled = false
        };

        _showItem = new ToolStripMenuItem("Show Desktop Boxes");
        _showItem.Click += (_, _) => Safe(() =>
        {
            _boxManager.SetVisible(true);
            UpdateChecks();
        });

        _hideItem = new ToolStripMenuItem("Hide Desktop Boxes");
        _hideItem.Click += (_, _) => Safe(() =>
        {
            _boxManager.SetVisible(false);
            UpdateChecks();
        });

        menu.Items.Add(versionHeader);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_showItem);
        menu.Items.Add(_hideItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("New Box", null, (_, _) => Safe(() => _boxManager.CreateBox()));
        menu.Items.Add("Settings...", null, (_, _) => Safe(_openSettings));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => Safe(_exit));

        // Refresh the checkmarks every time the menu is opened so it reflects the live state.
        menu.Opening += (_, _) => UpdateChecks();

        _notifyIcon = new NotifyIcon
        {
            Icon = LoadAppIcon(),
            Text = $"Desktop Icon Manager v{AppVersion.Current}",
            Visible = true,
            ContextMenuStrip = menu
        };

        _notifyIcon.DoubleClick += (_, _) => Safe(() =>
        {
            _boxManager.SetVisible(true);
            UpdateChecks();
        });

        UpdateChecks();
    }

    private static Icon LoadAppIcon()
    {
        try
        {
            var streamInfo = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/app.ico"));
            if (streamInfo is not null)
            {
                using var stream = streamInfo.Stream;
                return new Icon(stream, SystemInformation.SmallIconSize);
            }
        }
        catch
        {
            // Fall back to executable icon if embedded resource stream fails.
        }

        try
        {
            string? path = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(path))
            {
                Icon? icon = Icon.ExtractAssociatedIcon(path);
                if (icon is not null)
                {
                    return icon;
                }
            }
        }
        catch
        {
            // Fall back to the default icon if extraction fails.
        }

        return SystemIcons.Application;
    }

    private void UpdateChecks()
    {
        if (_showItem is not null)
        {
            _showItem.Checked = _boxManager.BoxesVisible;
        }

        if (_hideItem is not null)
        {
            _hideItem.Checked = !_boxManager.BoxesVisible;
        }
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
