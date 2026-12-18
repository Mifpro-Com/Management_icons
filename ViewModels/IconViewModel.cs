using System.Windows.Media;
using DesktopIconManager.Models;
using DesktopIconManager.Services;

namespace DesktopIconManager.ViewModels;

/// <summary>
/// Presentation wrapper for an <see cref="IconItem"/> including its extracted icon and availability.
/// </summary>
public sealed class IconViewModel
{
    public IconViewModel(IconItem item)
    {
        Item = item;
        Name = string.IsNullOrWhiteSpace(item.Name)
            ? ShortcutService.GetDisplayName(item.Path)
            : item.Name;
        IconSource = IconExtractorService.ExtractIcon(item.Path);
        IsAvailable = ShortcutService.IsItemAvailable(item.Path);
        ToolTip = IsAvailable
            ? item.Path
            : $"{item.Path}\n\nItem tidak tersedia.";
    }

    public IconItem Item { get; }

    public string Name { get; }

    public ImageSource? IconSource { get; }

    public bool IsAvailable { get; }

    public double Opacity => IsAvailable ? 1.0 : 0.45;

    public string ToolTip { get; }
}
