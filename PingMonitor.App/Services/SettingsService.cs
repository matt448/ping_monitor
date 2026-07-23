using System.IO;
using System.Text.Json;
using PingMonitor.App.Models;

namespace PingMonitor.App.Services;

public sealed class SettingsService
{
    private readonly string _settingsPath;

    public SettingsService()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var directory = Path.Combine(appData, "PingMonitor");
        Directory.CreateDirectory(directory);
        _settingsPath = Path.Combine(directory, "settings.json");
    }

    public async Task<IReadOnlyList<string>> LoadTargetsAsync()
    {
        if (!File.Exists(_settingsPath))
        {
            return Array.Empty<string>();
        }

        await using var stream = File.OpenRead(_settingsPath);
        var settings = await JsonSerializer.DeserializeAsync<AppSettings>(stream);
        return settings?.Targets?.ToArray() ?? Array.Empty<string>();
    }

    public async Task SaveTargetsAsync(IEnumerable<string> targets)
    {
        var settings = new AppSettings
        {
            Targets = targets.Distinct(StringComparer.OrdinalIgnoreCase).ToList()
        };

        await using var stream = File.Create(_settingsPath);
        await JsonSerializer.SerializeAsync(stream, settings, new JsonSerializerOptions
        {
            WriteIndented = true
        });
    }
}
