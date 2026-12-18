using System.Windows;
using DesktopIconManager.Interop;
using DesktopIconManager.Models;

namespace DesktopIconManager.Services;

/// <summary>
/// Clamps desktop box coordinates and dimensions so boxes stay reachable across resolution and monitor changes.
/// </summary>
public static class ScreenBoundsService
{
    public const double MinBoxWidth = 200;
    public const double MinBoxHeight = 140;
    private const double MinVisibleTitleMargin = 48;

    /// <summary>
    /// Returns the primary monitor work area in device-independent pixels.
    /// </summary>
    public static Rect GetWorkArea()
    {
        return GetTargetMonitorWorkAreaDips(0, 0);
    }

    public static void ClampBox(DesktopBox box)
    {
        box.Width = Math.Max(MinBoxWidth, box.Width);
        box.Height = Math.Max(MinBoxHeight, box.Height);

        Rect bounds = GetTargetMonitorWorkAreaDips(box.X + box.Width / 2, box.Y + 20);

        // Ensure box isn't wider or taller than the monitor work area.
        if (box.Width > bounds.Width)
        {
            box.Width = Math.Max(MinBoxWidth, bounds.Width);
        }
        if (box.Height > bounds.Height)
        {
            box.Height = Math.Max(MinBoxHeight, bounds.Height);
        }

        double maxX = bounds.Right - Math.Min(box.Width, MinVisibleTitleMargin * 2);
        double minX = bounds.Left - Math.Max(0, box.Width - MinVisibleTitleMargin * 2);

        // Prefer keeping the box fully inside the work area when it fits.
        if (box.Width <= bounds.Width)
        {
            minX = bounds.Left;
            maxX = bounds.Right - box.Width;
        }

        double minY = bounds.Top;
        double maxY = box.Height <= bounds.Height
            ? bounds.Bottom - box.Height
            : bounds.Bottom - MinVisibleTitleMargin;

        box.X = Math.Clamp(box.X, minX, Math.Max(minX, maxX));
        box.Y = Math.Clamp(box.Y, minY, Math.Max(minY, maxY));
    }

    private static Rect GetTargetMonitorWorkAreaDips(double centerDipX, double topDipY)
    {
        try
        {
            const uint MONITOR_DEFAULTTONEAREST = 2;
            double primaryDpiScale = GetPrimaryDpiScale();
            var pt = new NativeMethods.POINT
            {
                X = (int)Math.Round(centerDipX * primaryDpiScale),
                Y = (int)Math.Round(topDipY * primaryDpiScale)
            };

            IntPtr monitor = NativeMethods.MonitorFromPoint(pt, MONITOR_DEFAULTTONEAREST);
            if (monitor != IntPtr.Zero)
            {
                var info = new NativeMethods.MONITORINFO
                {
                    cbSize = (uint)System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.MONITORINFO>()
                };

                if (NativeMethods.GetMonitorInfo(monitor, ref info))
                {
                    double scale = GetMonitorDpiScale(monitor, primaryDpiScale);
                    double left = info.rcWork.Left / scale;
                    double top = info.rcWork.Top / scale;
                    double width = (info.rcWork.Right - info.rcWork.Left) / scale;
                    double height = (info.rcWork.Bottom - info.rcWork.Top) / scale;

                    if (width > 0 && height > 0)
                    {
                        return new Rect(left, top, width, height);
                    }
                }
            }
        }
        catch
        {
            // Fall back to WPF SystemParameters below.
        }

        Rect workArea = SystemParameters.WorkArea;
        return workArea.Width > 0 && workArea.Height > 0
            ? workArea
            : new Rect(0, 0, SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight);
    }

    private static double GetPrimaryDpiScale()
    {
        if (Application.Current?.MainWindow is { } w &&
            PresentationSource.FromVisual(w) is { CompositionTarget: not null } ps)
        {
            double scale = ps.CompositionTarget.TransformToDevice.M11;
            if (scale > 0)
            {
                return scale;
            }
        }

        try
        {
            uint dpi = NativeMethods.GetDpiForSystem();
            if (dpi > 0)
            {
                return dpi / 96.0;
            }
        }
        catch
        {
            // Fall through to identity scaling.
        }

        return 1.0;
    }

    private static double GetMonitorDpiScale(IntPtr monitor, double fallbackScale)
    {
        try
        {
            if (NativeMethods.GetDpiForMonitor(monitor, 0, out uint dpiX, out _) == 0 && dpiX > 0)
            {
                return dpiX / 96.0;
            }
        }
        catch
        {
            // Older Windows fallback
        }

        return fallbackScale;
    }
}
