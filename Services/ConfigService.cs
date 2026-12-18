using System.IO;
using System.Text.Json;
using DesktopIconManager.Models;

namespace DesktopIconManager.Services;

/// <summary>
/// Loads and persists application configuration in %AppData%\DesktopIconManager\config.json.
/// </summary>
public sealed class ConfigService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private bool _hasUnpreservedCorruptFile;

    /// <summary>True when Load created a brand-new config file because none existed.</summary>
    public bool WasCreated { get; private set; }

    public string ConfigDirectory { get; }
    public string ConfigFilePath { get; }

    public ConfigService(string? customDirectory = null)
    {
        ConfigDirectory = customDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "DesktopIconManager");
        ConfigFilePath = Path.Combine(ConfigDirectory, "config.json");
    }

    public (AppConfig Config, string? LoadError) Load()
    {
        try
        {
            Directory.CreateDirectory(ConfigDirectory);

            if (!File.Exists(ConfigFilePath))
            {
                WasCreated = true;
                var initial = new AppConfig();
                Save(initial);
                return (initial, null);
            }

            string json = File.ReadAllText(ConfigFilePath);
            if (string.IsNullOrWhiteSpace(json))
            {
                _hasUnpreservedCorruptFile = true;
                return (new AppConfig(), $"File konfigurasi kosong atau rusak:\n{ConfigFilePath}\n\nFile lama tidak ditimpa.");
            }

            var loaded = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions);
            if (loaded is null)
            {
                _hasUnpreservedCorruptFile = true;
                return (new AppConfig(), $"File konfigurasi tidak valid:\n{ConfigFilePath}\n\nFile lama tidak ditimpa.");
            }

            loaded.Boxes ??= new List<DesktopBox>();
            foreach (var box in loaded.Boxes)
            {
                box.Icons ??= new List<IconItem>();
                if (string.IsNullOrWhiteSpace(box.Id))
                {
                    box.Id = Guid.NewGuid().ToString("N")[..8];
                }
            }

            loaded.BoxOpacity = Math.Clamp(loaded.BoxOpacity, 0.25, 1.0);
            return (loaded, null);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            _hasUnpreservedCorruptFile = File.Exists(ConfigFilePath);
            return (new AppConfig(), $"Gagal membaca konfigurasi ({ex.Message}).\n\nFile lama di {ConfigFilePath} dipertahankan.");
        }
    }

    public void Save(AppConfig config)
    {
        Directory.CreateDirectory(ConfigDirectory);

        if (_hasUnpreservedCorruptFile && File.Exists(ConfigFilePath))
        {
            string backupName = $"config.corrupt-{DateTime.Now:yyyyMMdd-HHmmss}.json";
            string backupPath = Path.Combine(ConfigDirectory, backupName);
            File.Copy(ConfigFilePath, backupPath, overwrite: true);
            _hasUnpreservedCorruptFile = false;
        }

        string json = JsonSerializer.Serialize(config, JsonOptions);
        string tempPath = ConfigFilePath + ".tmp";
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, ConfigFilePath, overwrite: true);
    }
}
