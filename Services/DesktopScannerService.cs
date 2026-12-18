using System.IO;
using DesktopIconManager.Models;

namespace DesktopIconManager.Services;

public sealed record DesktopFolderInfo(string Path, string Name, List<IconItem> Items);

/// <summary>
/// Scans the user and public desktop for folders and collects the shortcuts/files inside them.
/// </summary>
public static class DesktopScannerService
{
    public static IReadOnlyList<DesktopFolderInfo> Scan()
    {
        var results = new List<DesktopFolderInfo>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (string desktop in GetDesktopPaths())
        {
            if (!Directory.Exists(desktop))
            {
                continue;
            }

            IEnumerable<string> directories;
            try
            {
                directories = Directory.EnumerateDirectories(desktop);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                continue;
            }

            foreach (string directory in directories)
            {
                if (!seen.Add(directory) || IsHiddenOrSystem(directory))
                {
                    continue;
                }

                string name = Path.GetFileName(directory);
                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                results.Add(new DesktopFolderInfo(directory, name, CollectFolderItems(directory)));
            }
        }

        results.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
        return results;
    }

    private static IEnumerable<string> GetDesktopPaths()
    {
        yield return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);
    }

    public static List<IconItem> CollectFolderItems(string folder)
    {
        var items = new List<IconItem>();

        try
        {
            foreach (string entry in Directory.EnumerateFileSystemEntries(folder))
            {
                if (IsHiddenOrSystem(entry))
                {
                    continue;
                }

                items.Add(new IconItem
                {
                    Name = ShortcutService.GetDisplayName(entry),
                    Path = entry
                });
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Keep whatever was collected so far.
        }

        items.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
        return items;
    }

    private static bool IsHiddenOrSystem(string path)
    {
        try
        {
            FileAttributes attributes = File.GetAttributes(path);
            return attributes.HasFlag(FileAttributes.Hidden) || attributes.HasFlag(FileAttributes.System);
        }
        catch
        {
            return false;
        }
    }
}
