using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DesktopIconManager.Interop;

namespace DesktopIconManager.Services;

/// <summary>
/// Extracts native Windows icons for files, shortcuts (.lnk), executables, and folders.
/// </summary>
public static class IconExtractorService
{
    public static ImageSource? ExtractIcon(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        bool exists = File.Exists(path) || Directory.Exists(path);
        uint flags = NativeMethods.SHGFI_ICON | NativeMethods.SHGFI_LARGEICON;
        uint attributes = 0;

        if (!exists)
        {
            flags |= NativeMethods.SHGFI_USEFILEATTRIBUTES;
            attributes = string.IsNullOrEmpty(Path.GetExtension(path))
                ? NativeMethods.FILE_ATTRIBUTE_DIRECTORY
                : NativeMethods.FILE_ATTRIBUTE_NORMAL;
        }

        var shfi = new NativeMethods.SHFILEINFO();
        IntPtr result = NativeMethods.SHGetFileInfo(
            path,
            attributes,
            ref shfi,
            (uint)Marshal.SizeOf<NativeMethods.SHFILEINFO>(),
            flags);

        if (result == IntPtr.Zero || shfi.hIcon == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            BitmapSource bitmap = Imaging.CreateBitmapSourceFromHIcon(
                shfi.hIcon,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            bitmap.Freeze();
            return bitmap;
        }
        finally
        {
            NativeMethods.DestroyIcon(shfi.hIcon);
        }
    }
}
