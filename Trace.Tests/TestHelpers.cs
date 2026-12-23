namespace Trace.Tests;

/// <summary>Случайные числа по сценарию: позволяет получить заранее известную головоломку.</summary>
internal sealed class ScriptedRandom : IRandom
{
    private readonly int[] values;
    private int index;

    public ScriptedRandom(params int[] values) => this.values = values;

    public int Next(int maxExclusive) => values[index++ % values.Length] % maxExclusive;
}
