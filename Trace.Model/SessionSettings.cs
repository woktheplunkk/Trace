namespace Trace.Model;

/// <summary>Параметры сложности миссии и купленные улучшения.</summary>
public sealed record SessionSettings(double TraceSpeed = 1.0, bool ForgiveFirstMistake = false)
{
    public static SessionSettings Default { get; } = new SessionSettings();

    public IReadOnlyCollection<Upgrade> Upgrades { get; init; } = Array.Empty<Upgrade>();
}
