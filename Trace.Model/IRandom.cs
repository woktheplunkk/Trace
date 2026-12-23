namespace Trace.Model;

/// <summary>Источник случайных чисел. Подменяется в тестах, чтобы результат был предсказуемым.</summary>
public interface IRandom
{
    /// <summary>Случайное число от 0 (включительно) до maxExclusive (не включая).</summary>
    int Next(int maxExclusive);
}

public sealed class SystemRandom : IRandom
{
    private readonly Random random;

    public SystemRandom() => random = new Random();

    public SystemRandom(int seed) => random = new Random(seed);

    public int Next(int maxExclusive) => random.Next(maxExclusive);
}
