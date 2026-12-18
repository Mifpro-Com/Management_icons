using System.Text.Json.Serialization;

namespace DesktopIconManager.Models;

/// <summary>
/// Represents a grouped box displayed on the Windows desktop.
/// </summary>
public sealed class DesktopBox
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];

    [JsonPropertyName("title")]
    public string Title { get; set; } = "New Box";

    [JsonPropertyName("x")]
    public double X { get; set; } = 80;

    [JsonPropertyName("y")]
    public double Y { get; set; } = 80;

    [JsonPropertyName("width")]
    public double Width { get; set; } = 320;

    [JsonPropertyName("height")]
    public double Height { get; set; } = 240;

    [JsonPropertyName("icons")]
    public List<IconItem> Icons { get; set; } = new();

    /// <summary>
    /// When set, this box is auto-generated from a desktop folder and mirrors its contents.
    /// </summary>
    [JsonPropertyName("sourceFolder")]
    public string? SourceFolder { get; set; }

    /// <summary>
    /// True once the user has moved or resized the box manually; auto-layout will leave it alone.
    /// </summary>
    [JsonPropertyName("positionCustomized")]
    public bool PositionCustomized { get; set; }
}
