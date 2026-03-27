using System.Text.Json;

namespace AirPlayReceiver.Services;

public sealed class AppSettingsService
{
    public AppSettingsService()
    {
        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AirPlayReceiver");

        Directory.CreateDirectory(directory);
        SettingsFilePath = Path.Combine(directory, "settings.json");
    }

    public string SettingsFilePath { get; }

    public async Task<ReceiverSettings> LoadAsync()
    {
        if (!File.Exists(SettingsFilePath))
        {
            return new ReceiverSettings();
        }

        await using var stream = File.OpenRead(SettingsFilePath);
        return await JsonSerializer.DeserializeAsync(stream, AppSettingsJsonContext.Default.ReceiverSettings)
            ?? new ReceiverSettings();
    }

    public async Task SaveAsync(ReceiverSettings settings)
    {
        await using var stream = File.Create(SettingsFilePath);
        await JsonSerializer.SerializeAsync(stream, settings, AppSettingsJsonContext.Default.ReceiverSettings);
    }
}
