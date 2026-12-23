using Trace.Model.Missions;

namespace Trace.Model;

/// <summary>Последовательность миссий. Следующая открывается после прохождения предыдущей.</summary>
public sealed class Campaign
{
    public Campaign(IReadOnlyList<Mission> missions)
    {
        ArgumentNullException.ThrowIfNull(missions);
        if (missions.Count == 0)
            throw new ArgumentException("В кампании должна быть хотя бы одна миссия.", nameof(missions));
        if (missions.Select(m => m.Id).Distinct().Count() != missions.Count)
            throw new ArgumentException("Идентификаторы миссий должны быть уникальны.", nameof(missions));

        Missions = missions;
    }

    public IReadOnlyList<Mission> Missions { get; }

    public static Campaign Default() => new Campaign(new[]
    {
        TutorialMission.Create(),
        ContractorMission.Create(),
        CoreMission.Create()
    });

    public bool IsUnlocked(Profile profile, int index) =>
        index == 0 || (index > 0 && index < Missions.Count && profile.IsCompleted(Missions[index - 1].Id));

    /// <summary>Первая непройденная миссия; если всё пройдено, начинаем сначала.</summary>
    public int NextIndex(Profile profile)
    {
        for (var i = 0; i < Missions.Count; i++)
            if (!profile.IsCompleted(Missions[i].Id))
                return i;
        return 0;
    }
}
