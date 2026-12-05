using System.Text.Json;

namespace AlarmClock.Core;

public static class SettingsService
{
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "AlarmClock");
    private static readonly string SettingsPath = Path.Combine(Folder, "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static AlarmSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsPath))
                return new AlarmSettings();

            var settings = JsonSerializer.Deserialize<AlarmSettings>(
                File.ReadAllText(SettingsPath), JsonOptions) ?? new AlarmSettings();
            settings.Normalize();
            return settings;
        }
        catch (JsonException)
        {
            // Повреждённый файл не должен останавливать запуск приложения.
            return new AlarmSettings();
        }
        catch (IOException)
        {
            return new AlarmSettings();
        }
        catch (UnauthorizedAccessException)
        {
            return new AlarmSettings();
        }
    }

    public static void Save(AlarmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.Normalize();
        Directory.CreateDirectory(Folder);

        var temporaryPath = SettingsPath + ".tmp";
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(temporaryPath, json);

        // Замена файла снижает риск оставить JSON частично записанным.
        File.Move(temporaryPath, SettingsPath, overwrite: true);
    }

    public static string GetSettingsFilePath() => SettingsPath;
}