using DesktopIconManager.Models;

namespace DesktopIconManager.ViewModels;

/// <summary>
/// Payload used when dragging an icon between boxes.
/// </summary>
public sealed class IconDragData
{
    public const string Format = "DesktopIconManager.IconDrag";

    public IconDragData(string sourceBoxId, IconItem item)
    {
        SourceBoxId = sourceBoxId;
        Item = item;
    }

    public string SourceBoxId { get; }

    public IconItem Item { get; }
}
