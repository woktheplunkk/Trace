using System.Text.Json;

namespace Trace.App.Views;

/// <summary>Настройки приложения, не относящиеся к игровому прогрессу.</summary>
public sealed class AudioSettings
{
    public int Volume { get; set; } = 70;

    public static AudioSettings Load(string path)
    {
        try
        {
            if (!File.Exists(path)) return new AudioSettings();
            return JsonSerializer.Deserialize<AudioSettings>(File.ReadAllText(path)) ?? new AudioSettings();
        }
        catch
        {
            return new AudioSettings();
        }
    }

    public void Save(string path)
    {
        try
        {
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(path, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // Ошибка записи настроек не должна мешать запуску игры.
        }
    }
}
