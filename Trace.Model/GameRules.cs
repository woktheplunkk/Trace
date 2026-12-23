namespace Trace.Model;

/// <summary>Все числовые правила игры в одном месте: их легко менять и проверять тестами.</summary>
public static class GameRules
{
    public const double MaxTrace = 100;
    public const int MaxSecurityLevel = 5;

    public const double BasePassiveTracePerSecond = 0.25;
    public const double ProxySlowdownStep = 0.2;
    public const double MinPassiveMultiplier = 0.2;

    public const double BaseHackNoise = 5;
    public const double NoisePerSecurityLevel = 3;
    public const double HoneypotNoise = 30;

    public const int PuzzleAttempts = 4;
    public const double WrongGuessNoise = 6;

    public const double SpoofReduction = 15;
    public const double SpoofCooldown = 20;
    public const double SnifferNoise = 4;
    public const double SnifferCooldown = 15;

    public const double QuietHandsBonus = 2;
    public const double FastSnifferNoise = 2;
    public const double FastSnifferCooldown = 8;
    public const double DeepSpoofBonus = 10;
    public const int ExtraPuzzleAttempts = 1;
    public const int ExtraPortMoves = 3;

    public static double HackNoise(Node node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return node.Type == NodeType.Honeypot
            ? HoneypotNoise
            : BaseHackNoise + NoisePerSecurityLevel * node.SecurityLevel;
    }

    public static int PuzzleWordCount(int securityLevel) => 4 + securityLevel;

    public static int PortCount(int securityLevel) => securityLevel >= 4 ? 6 : 5;

    public static int PortScramble(int securityLevel) => securityLevel + 1;

    public static int PortMoves(int securityLevel) => PortScramble(securityLevel) + 4;

    /// <summary>Оценка за миссию по итоговой трассировке: чем тише, тем лучше.</summary>
    public static int StarsFor(double trace) => trace <= 35 ? 3 : trace <= 65 ? 2 : 1;
}
