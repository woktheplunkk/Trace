namespace Trace.Model;

public enum Upgrade
{
    QuietHands,
    FastSniffer,
    ExtraChannel,
    DeepSpoof
}

public sealed record UpgradeInfo(Upgrade Upgrade, string Title, string Description, int Cost);

/// <summary>Что можно купить в магазине между миссиями.</summary>
public static class UpgradeCatalog
{
    public static IReadOnlyList<UpgradeInfo> All { get; } = new[]
    {
        new UpgradeInfo(Upgrade.QuietHands, "Тихие руки",
            $"Взлом узла шумит на {GameRules.QuietHandsBonus:0}% меньше.", 300),
        new UpgradeInfo(Upgrade.FastSniffer, "Быстрый сниффер",
            $"Перезарядка {GameRules.FastSnifferCooldown:0} с и шум {GameRules.FastSnifferNoise:0}%.", 250),
        new UpgradeInfo(Upgrade.ExtraChannel, "Запасной канал",
            $"+{GameRules.ExtraPuzzleAttempts} попытка в паролях и +{GameRules.ExtraPortMoves} хода в портах.", 400),
        new UpgradeInfo(Upgrade.DeepSpoof, "Глубокая подмена",
            $"Подмена IP снижает трассировку на {GameRules.SpoofReduction + GameRules.DeepSpoofBonus:0}%.", 350)
    };

    public static UpgradeInfo Get(Upgrade upgrade) => All.First(u => u.Upgrade == upgrade);
}
