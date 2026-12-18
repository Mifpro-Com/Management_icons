using System.Diagnostics;
using System.IO;

namespace DesktopIconManager.Services;

/// <summary>
/// Opens files, folders, shortcuts, and executables using the Windows shell.
/// </summary>
public static class ItemLauncher
{
    public static bool TryOpen(string path, out string? error)
    {
        error = null;

        if (string.IsNullOrWhiteSpace(path))
        {
            error = "Path item kosong.";
            return false;
        }

        if (!File.Exists(path) && !Directory.Exists(path))
        {
            error = "Item tidak tersedia. File atau folder mungkin sudah dipindahkan atau dihapus.";
            return false;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            });
            return true;
        }
        catch (Exception ex)
        {
            error = $"Gagal membuka item: {ex.Message}";
            return false;
        }
    }
}
