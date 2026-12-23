using System.Text.Json;

namespace Trace.Model.Persistence;

/// <summary>Сохраняет профиль в JSON-файл. Любые проблемы с диском не должны ломать игру.</summary>
public sealed class JsonProfileStorage : IProfileStorage
{
    private readonly string path;

    public JsonProfileStorage(string path)
    {
        this.path = path ?? throw new ArgumentNullException(nameof(path));
    }

    public Profile Load()
    {
        try
        {
            if (!File.Exists(path))
                return new Profile();

            var data = JsonSerializer.Deserialize<ProfileData>(File.ReadAllText(path));
            if (data == null)
                return new Profile();

            var owned = new List<Upgrade>();
            foreach (var name in data.Upgrades ?? new List<string>())
                if (Enum.TryParse<Upgrade>(name, out var upgrade))
                    owned.Add(upgrade);

            return Profile.Restore(data.Credits, owned, data.BestStars ?? new Dictionary<string, int>());
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            return new Profile();
        }
    }

    public void Save(Profile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var data = new ProfileData
        {
            Credits = profile.Credits,
            Upgrades = profile.Upgrades.Select(u => u.ToString()).ToList(),
            BestStars = profile.BestStars.ToDictionary(p => p.Key, p => p.Value)
        };

        try
        {
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
            File.WriteAllText(path, JsonSerializer.Serialize(data));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Не удалось сохранить: играть можно дальше, прогресс просто не запишется.
        }
    }

    private sealed class ProfileData
    {
        public int Credits { get; set; }
        public List<string>? Upgrades { get; set; }
        public Dictionary<string, int>? BestStars { get; set; }
    }
}
