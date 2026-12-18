using System.IO;

namespace DesktopIconManager.Services;

/// <summary>
/// Helpers for physically moving files/folders into a target folder without overwriting.
/// </summary>
public static class FileMoveService
{
    /// <summary>
    /// Moves <paramref name="sourcePath"/> into <paramref name="folder"/>.
    /// Returns the new path, or <c>null</c> when the source is missing or already inside the folder.
    /// </summary>
    public static string? MoveIntoFolder(string sourcePath, string folder)
    {
        if (!File.Exists(sourcePath) && !Directory.Exists(sourcePath))
        {
            return null;
        }

        string fullSource = Path.GetFullPath(sourcePath);
        string fullFolder = Path.GetFullPath(folder)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;

        if (fullSource.StartsWith(fullFolder, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        bool isDirectory = Directory.Exists(fullSource);
        string destination = Path.Combine(folder, Path.GetFileName(fullSource));
        destination = GetUniqueDestination(destination, isDirectory);

        if (isDirectory)
        {
            Directory.Move(fullSource, destination);
        }
        else
        {
            File.Move(fullSource, destination);
        }

        return destination;
    }

    public static string GetUniqueDestination(string destination, bool isDirectory)
    {
        if (!File.Exists(destination) && !Directory.Exists(destination))
        {
            return destination;
        }

        string directory = Path.GetDirectoryName(destination) ?? string.Empty;
        string fileName = Path.GetFileName(destination);
        string baseName = isDirectory ? fileName : Path.GetFileNameWithoutExtension(fileName);
        string extension = isDirectory ? string.Empty : Path.GetExtension(fileName);

        for (int i = 2; i < 1000; i++)
        {
            string candidate = Path.Combine(directory, $"{baseName} ({i}){extension}");
            if (!File.Exists(candidate) && !Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        return destination;
    }
}
