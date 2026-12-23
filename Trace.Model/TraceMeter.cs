namespace Trace.Model;

/// <summary>Шкала трассировки от 0 до GameRules.MaxTrace.</summary>
public sealed class TraceMeter
{
    public double Value { get; private set; }

    public bool IsCaught => Value >= GameRules.MaxTrace;

    public void Add(double amount)
    {
        if (amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount));
        Value = Math.Min(GameRules.MaxTrace, Value + amount);
    }

    public void Reduce(double amount)
    {
        if (amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount));
        Value = Math.Max(0, Value - amount);
    }
}
