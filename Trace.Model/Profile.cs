namespace Trace.Model;

public enum PurchaseResult
{
    Bought,
    NotEnoughCredits,
    AlreadyOwned
}

/// <summary>Прогресс игрока между миссиями: деньги, купленные улучшения, лучшие оценки.</summary>
public sealed class Profile
{
    private readonly HashSet<Upgrade> upgrades = new();
    private readonly Dictionary<string, int> bestStars = new();

    public int Credits { get; private set; }

    public IReadOnlyCollection<Upgrade> Upgrades => upgrades;

    public IReadOnlyDictionary<string, int> BestStars => bestStars;

    public bool Owns(Upgrade upgrade) => upgrades.Contains(upgrade);

    public bool IsCompleted(string missionId) => bestStars.ContainsKey(missionId);

    public int StarsFor(string missionId) => bestStars.TryGetValue(missionId, out var stars) ? stars : 0;

    /// <summary>Записывает прохождение. Награда выдаётся только за первое прохождение; возвращает выданную сумму.</summary>
    public int CompleteMission(string missionId, int stars, int reward)
    {
        if (stars < 1 || stars > 3)
            throw new ArgumentOutOfRangeException(nameof(stars));
        if (reward < 0)
            throw new ArgumentOutOfRangeException(nameof(reward));

        var firstTime = !bestStars.ContainsKey(missionId);
        bestStars[missionId] = Math.Max(stars, StarsFor(missionId));
        if (!firstTime)
            return 0;

        Credits += reward;
        return reward;
    }

    public PurchaseResult Buy(Upgrade upgrade)
    {
        if (upgrades.Contains(upgrade))
            return PurchaseResult.AlreadyOwned;

        var cost = UpgradeCatalog.Get(upgrade).Cost;
        if (Credits < cost)
            return PurchaseResult.NotEnoughCredits;

        Credits -= cost;
        upgrades.Add(upgrade);
        return PurchaseResult.Bought;
    }

    internal static Profile Restore(int credits, IEnumerable<Upgrade> owned, IReadOnlyDictionary<string, int> stars)
    {
        var profile = new Profile { Credits = Math.Max(0, credits) };
        foreach (var upgrade in owned)
            profile.upgrades.Add(upgrade);
        foreach (var (id, count) in stars)
            if (count >= 1 && count <= 3)
                profile.bestStars[id] = count;
        return profile;
    }
}
