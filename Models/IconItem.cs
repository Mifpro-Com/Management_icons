using System.Text.Json.Serialization;

namespace DesktopIconManager.Models;

/// <summary>
/// Represents a single shortcut, file, folder, or executable entry inside a desktop box.
/// </summary>
public sealed class IconItem
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("path")]
    public string Path { get; set; } = string.Empty;
}
