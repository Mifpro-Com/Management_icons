using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using DesktopIconManager.Interop;

namespace DesktopIconManager.Services;

/// <summary>
/// Resolves Windows shortcut (.lnk) targets and verifies whether items are available on disk.
/// </summary>
public static class ShortcutService
{
    public static bool IsItemAvailable(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        if (Directory.Exists(path))
        {
            return true;
        }

        if (!File.Exists(path))
        {
            return false;
        }

        if (path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
        {
            string? target = TryResolveShortcutTarget(path);
            if (!string.IsNullOrWhiteSpace(target) && Path.IsPathRooted(target))
            {
                return File.Exists(target) || Directory.Exists(target);
            }
        }

        return true;
    }

    public static string? TryResolveShortcutTarget(string lnkPath)
    {
        if (!File.Exists(lnkPath))
        {
            return null;
        }

        NativeMethods.ShellLink? link = null;
        try
        {
            link = new NativeMethods.ShellLink();
            var persistFile = (NativeMethods.IPersistFile)link;
            persistFile.Load(lnkPath, 0);

            var shellLink = (NativeMethods.IShellLinkW)link;
            var buffer = new StringBuilder(1024);
            shellLink.GetPath(buffer, buffer.Capacity, IntPtr.Zero, 0);
            string resolved = buffer.ToString().Trim();
            return string.IsNullOrEmpty(resolved) ? null : resolved;
        }
        catch (COMException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
        finally
        {
            if (link is not null && Marshal.IsComObject(link))
            {
                Marshal.ReleaseComObject(link);
            }
        }
    }

    public static string GetDisplayName(string path)
    {
        string trimmed = path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (string.IsNullOrEmpty(trimmed))
        {
            return path;
        }

        if (Directory.Exists(trimmed))
        {
            string dirName = Path.GetFileName(trimmed);
            return string.IsNullOrEmpty(dirName) ? trimmed : dirName;
        }

        if (trimmed.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ||
            trimmed.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
            trimmed.EndsWith(".url", StringComparison.OrdinalIgnoreCase))
        {
            return Path.GetFileNameWithoutExtension(trimmed);
        }

        return Path.GetFileName(trimmed);
    }
}
