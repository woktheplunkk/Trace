namespace Trace.Model.Persistence;

public interface IProfileStorage
{
    /// <summary>Читает профиль. Если сохранения нет или оно повреждено, возвращает пустой профиль.</summary>
    Profile Load();

    void Save(Profile profile);
}

/// <summary>Хранилище в памяти: для тестов и на случай, если писать на диск нельзя.</summary>
public sealed class MemoryProfileStorage : IProfileStorage
{
    private Profile? saved;

    public int SaveCount { get; private set; }

    public Profile Load() => saved ?? new Profile();

    public void Save(Profile profile)
    {
        saved = profile;
        SaveCount++;
    }
}
