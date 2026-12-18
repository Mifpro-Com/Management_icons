using System.Text.Json.Serialization;

namespace DesktopIconManager.Models;

/// <summary>
/// Root configuration persisted to config.json.
/// </summary>
public sealed class AppConfig
{
    [JsonPropertyName("boxesVisible")]
    public bool BoxesVisible { get; set; } = true;

    [JsonPropertyName("boxOpacity")]
    public double BoxOpacity { get; set; } = 0.80;

    [JsonPropertyName("boxes")]
    public List<DesktopBox> Boxes { get; set; } = new();
}
