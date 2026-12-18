using System.IO;
using System.Windows;
using System.Windows.Threading;
using DesktopIconManager.Models;
using DesktopIconManager.Views;
using Microsoft.Win32;

namespace DesktopIconManager.Services;

/// <summary>
/// Owns the live box windows and keeps the persisted configuration in sync.
/// </summary>
public sealed class BoxManager : IDisposable
{
    private readonly AppConfig _config;
    private readonly ConfigService _configService;
    private readonly Dictionary<string, BoxWindow> _windows = new();
    private readonly DispatcherTimer _saveTimer;
    private bool _disposed;

    public BoxManager(AppConfig config, ConfigService configService)
    {
        _config = config;
        _configService = configService;
        BoxesVisible = config.BoxesVisible;

        _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _saveTimer.Tick += (_, _) =>
        {
            _saveTimer.Stop();
            SaveNow();
        };

        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
    }

    public bool BoxesVisible { get; private set; }

    public double Opacity => _config.BoxOpacity;

    public IReadOnlyCollection<BoxWindow> Windows => _windows.Values;

    public void CreateAll()
    {
        foreach (var box in _config.Boxes.ToList())
        {
            CreateWindow(box);
        }
    }

    /// <summary>
    /// Creates or refreshes boxes so each desktop folder is represented by a box containing its items.
    /// </summary>
    public void SyncFromDesktop()
    {
        var folders = DesktopScannerService.Scan();

        var bySource = new Dictionary<string, DesktopBox>(StringComparer.OrdinalIgnoreCase);
        foreach (var box in _config.Boxes)
        {
            if (!string.IsNullOrWhiteSpace(box.SourceFolder) && !bySource.ContainsKey(box.SourceFolder!))
            {
                bySource[box.SourceFolder!] = box;
            }
        }

        var unassigned = _config.Boxes
            .Where(b => string.IsNullOrWhiteSpace(b.SourceFolder))
            .ToList();

        var folderPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var newBoxes = new List<DesktopBox>();

        foreach (var folder in folders)
        {
            folderPaths.Add(folder.Path);

            if (bySource.TryGetValue(folder.Path, out var existing))
            {
                existing.Title = folder.Name;
                existing.Icons = folder.Items;
                RefreshWindow(existing);
                continue;
            }

            var adopted = unassigned.FirstOrDefault(b =>
                string.Equals(b.Title, folder.Name, StringComparison.OrdinalIgnoreCase));

            if (adopted is not null)
            {
                unassigned.Remove(adopted);
                adopted.SourceFolder = folder.Path;
                adopted.Title = folder.Name;
                adopted.Icons = folder.Items;
                RefreshWindow(adopted);
                continue;
            }

            var box = new DesktopBox
            {
                Title = folder.Name,
                SourceFolder = folder.Path,
                Icons = folder.Items
            };

            _config.Boxes.Add(box);
            newBoxes.Add(box);
        }

        // Remove auto-generated boxes whose source folder no longer exists.
        var stale = _config.Boxes
            .Where(b => !string.IsNullOrWhiteSpace(b.SourceFolder) && !folderPaths.Contains(b.SourceFolder!))
            .ToList();

        foreach (var box in stale)
        {
            RemoveBox(box);
        }

        AutoLayoutBoxes();

        foreach (var box in newBoxes)
        {
            CreateWindow(box);
        }

        ScheduleSave();
    }

    private void RefreshWindow(DesktopBox box)
    {
        if (_windows.TryGetValue(box.Id, out var window))
        {
            window.RefreshTitle();
            window.RefreshIcons();
        }
    }

    /// <summary>
    /// Arranges auto-generated boxes in a grid that fits the current work area.
    /// Boxes whose position/size was changed manually are left untouched.
    /// </summary>
    private void AutoLayoutBoxes()
    {
        var autoBoxes = _config.Boxes
            .Where(b => !string.IsNullOrWhiteSpace(b.SourceFolder) && !b.PositionCustomized)
            .ToList();

        if (autoBoxes.Count == 0)
        {
            return;
        }

        Rect work = ScreenBoundsService.GetWorkArea();
        const double gap = 16;
        const double preferredWidth = 320;
        const double preferredHeight = 240;

        int columns = Math.Max(1, (int)((work.Width - gap) / (preferredWidth + gap)));
        columns = Math.Min(columns, autoBoxes.Count);
        int rows = (int)Math.Ceiling(autoBoxes.Count / (double)columns);

        double boxWidth = (work.Width - gap * (columns + 1)) / columns;
        double boxHeight = (work.Height - gap * (rows + 1)) / rows;

        boxWidth = Math.Clamp(boxWidth, ScreenBoundsService.MinBoxWidth, preferredWidth);
        boxHeight = Math.Clamp(boxHeight, ScreenBoundsService.MinBoxHeight, preferredHeight);

        for (int i = 0; i < autoBoxes.Count; i++)
        {
            var box = autoBoxes[i];
            int column = i % columns;
            int row = i / columns;

            box.Width = boxWidth;
            box.Height = boxHeight;
            box.X = work.Left + gap + column * (boxWidth + gap);
            box.Y = work.Top + gap + row * (boxHeight + gap);
            ScreenBoundsService.ClampBox(box);

            if (_windows.TryGetValue(box.Id, out var window))
            {
                window.ApplyBoundsFromModel();
            }
        }
    }

    public BoxWindow CreateBox(string? title = null)
    {
        if (!BoxesVisible)
        {
            SetVisible(true);
        }

        string folderName = string.IsNullOrWhiteSpace(title) ? "New Box" : title.Trim();
        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        string folderPath = CreateUniqueFolder(desktop, folderName);

        var box = new DesktopBox
        {
            Title = Path.GetFileName(folderPath),
            SourceFolder = folderPath
        };

        _config.Boxes.Add(box);
        AutoLayoutBoxes();

        var window = CreateWindow(box);
        window.Show();
        window.Activate();
        ScheduleSave();
        return window;
    }

    private static string CreateUniqueFolder(string parent, string name)
    {
        string candidate = Path.Combine(parent, name);

        if (!Directory.Exists(candidate) && !File.Exists(candidate))
        {
            Directory.CreateDirectory(candidate);
            return candidate;
        }

        for (int i = 2; i < 1000; i++)
        {
            candidate = Path.Combine(parent, $"{name} ({i})");

            if (!Directory.Exists(candidate) && !File.Exists(candidate))
            {
                Directory.CreateDirectory(candidate);
                return candidate;
            }
        }

        throw new IOException($"Tidak dapat membuat folder unik untuk \"{name}\".");
    }

    public void RemoveBox(DesktopBox box)
    {
        if (_windows.TryGetValue(box.Id, out var window))
        {
            _windows.Remove(box.Id);
            window.Close();
        }

        _config.Boxes.Remove(box);
        ScheduleSave();
    }

    public void MoveIcon(string sourceBoxId, string targetBoxId, IconItem item)
    {
        if (sourceBoxId == targetBoxId)
        {
            return;
        }

        var source = _config.Boxes.FirstOrDefault(b => b.Id == sourceBoxId);
        var target = _config.Boxes.FirstOrDefault(b => b.Id == targetBoxId);
        if (source is null || target is null)
        {
            return;
        }

        bool sourceHasFolder = !string.IsNullOrWhiteSpace(source.SourceFolder) && Directory.Exists(source.SourceFolder);
        bool targetHasFolder = !string.IsNullOrWhiteSpace(target.SourceFolder) && Directory.Exists(target.SourceFolder);

        // When the target box mirrors a folder, move the file on disk so the change persists.
        if (targetHasFolder)
        {
            string? moved = FileMoveService.MoveIntoFolder(item.Path, target.SourceFolder!);
            if (moved is not null)
            {
                item.Path = moved;
                item.Name = ShortcutService.GetDisplayName(moved);
            }
        }

        source.Icons.Remove(item);
        target.Icons.Add(item);

        if (sourceHasFolder && targetHasFolder)
        {
            // Both boxes mirror folders on disk; re-read so the lists match reality.
            source.Icons = DesktopScannerService.CollectFolderItems(source.SourceFolder!);
            target.Icons = DesktopScannerService.CollectFolderItems(target.SourceFolder!);
        }

        if (_windows.TryGetValue(sourceBoxId, out var sourceWindow))
        {
            sourceWindow.RefreshIcons();
        }

        if (_windows.TryGetValue(targetBoxId, out var targetWindow))
        {
            targetWindow.RefreshIcons();
        }

        ScheduleSave();
    }

    /// <summary>
    /// Renames a box and, when it mirrors a desktop folder, renames that folder too.
    /// Returns <c>false</c> with an error message when the rename cannot be performed.
    /// </summary>
    public bool RenameBox(DesktopBox box, string newTitle, out string? error)
    {
        error = null;
        newTitle = newTitle.Trim();

        if (string.IsNullOrEmpty(newTitle))
        {
            error = "Judul tidak boleh kosong.";
            return false;
        }

        if (newTitle.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            error = "Judul mengandung karakter yang tidak valid untuk nama folder.";
            return false;
        }

        string? oldFolder = box.SourceFolder;
        if (!string.IsNullOrWhiteSpace(oldFolder) && Directory.Exists(oldFolder))
        {
            string parent = Path.GetDirectoryName(oldFolder) ?? string.Empty;
            string newFolder = Path.Combine(parent, newTitle);

            if (!string.Equals(
                    Path.GetFullPath(oldFolder),
                    Path.GetFullPath(newFolder),
                    StringComparison.OrdinalIgnoreCase))
            {
                if (Directory.Exists(newFolder) || File.Exists(newFolder))
                {
                    error = $"Folder \"{newTitle}\" sudah ada di Desktop.";
                    return false;
                }

                try
                {
                    Directory.Move(oldFolder, newFolder);
                }
                catch (Exception ex)
                {
                    error = $"Gagal mengganti nama folder: {ex.Message}";
                    return false;
                }

                foreach (var icon in box.Icons)
                {
                    if (!string.IsNullOrEmpty(icon.Path) &&
                        icon.Path.StartsWith(oldFolder, StringComparison.OrdinalIgnoreCase))
                    {
                        string relative = Path.GetRelativePath(oldFolder, icon.Path);
                        icon.Path = Path.Combine(newFolder, relative);
                    }
                }

                box.SourceFolder = newFolder;
            }
        }

        box.Title = newTitle;
        ScheduleSave();
        return true;
    }

    public void SetVisible(bool visible)
    {
        BoxesVisible = visible;
        _config.BoxesVisible = visible;

        foreach (var window in _windows.Values)
        {
            if (visible)
            {
                window.Show();
            }
            else
            {
                window.Hide();
            }
        }

        ScheduleSave();
    }

    /// <summary>
    /// Shows every box and raises it above other application windows (used by the global hotkey).
    /// </summary>
    public void ShowAndBringToFront()
    {
        BoxesVisible = true;
        _config.BoxesVisible = true;

        Log($"ShowAndBringToFront count={_windows.Count}");
        foreach (var window in _windows.Values)
        {
            if (window.WindowState == WindowState.Minimized)
            {
                window.WindowState = WindowState.Normal;
            }

            window.Show();
            window.BringToFront();
            Log($"  box visible={window.IsVisible} state={window.WindowState} left={window.Left} top={window.Top} w={window.Width} h={window.Height}");
        }

        ScheduleSave();
    }

    private static void Log(string message)
    {
        try
        {
            File.AppendAllText(
                Path.Combine(Path.GetTempPath(), "DesktopIconManager-hotkey.log"),
                $"{DateTime.Now:HH:mm:ss.fff} {message}{Environment.NewLine}");
        }
        catch
        {
            // Logging must never break the app.
        }
    }

    public void ApplyOpacity(double value)
    {
        _config.BoxOpacity = Math.Clamp(value, 0.25, 1.0);

        foreach (var window in _windows.Values)
        {
            window.SetOpacity(_config.BoxOpacity);
        }

        ScheduleSave();
    }

    public void ScheduleSave()
    {
        if (_disposed)
        {
            return;
        }

        _saveTimer.Stop();
        _saveTimer.Start();
    }

    public void SaveNow()
    {
        try
        {
            _configService.Save(_config);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Gagal menyimpan konfigurasi: {ex.Message}",
                "Desktop Icon Manager",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private BoxWindow CreateWindow(DesktopBox box)
    {
        ScreenBoundsService.ClampBox(box);
        var window = new BoxWindow(box, this);
        _windows[box.Id] = window;
        window.Closed += (_, _) => _windows.Remove(box.Id);

        if (BoxesVisible)
        {
            window.Show();
        }

        return window;
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        // SystemEvents raises this on a non-UI thread; marshal back to the dispatcher.
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null)
        {
            return;
        }

        if (!dispatcher.CheckAccess())
        {
            dispatcher.BeginInvoke(new Action(HandleDisplaySettingsChanged));
            return;
        }

        HandleDisplaySettingsChanged();
    }

    private void HandleDisplaySettingsChanged()
    {
        foreach (var box in _config.Boxes)
        {
            ScreenBoundsService.ClampBox(box);

            if (_windows.TryGetValue(box.Id, out var window))
            {
                window.ApplyBoundsFromModel();
            }
        }

        ScheduleSave();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        _saveTimer.Stop();
        SaveNow();
    }
}
