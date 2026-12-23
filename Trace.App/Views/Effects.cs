namespace Trace.App.Views;

/// <summary>Короткие визуальные эффекты: тряска, красная вспышка, кольца вокруг взломанных узлов.</summary>
public sealed class Effects
{
    private const double ShakeDuration = 0.25;
    private const double RingDuration = 0.8;

    private readonly List<(string NodeId, double Age)> rings = new();
    private double shakeLeft;
    private double shakeAmplitude;

    public Random Random { get; } = new Random();
    public double Time { get; private set; }
    public double Flash { get; private set; }
    public IReadOnlyList<(string NodeId, double Age)> Rings => rings;

    public void Update(double seconds)
    {
        Time += seconds;
        shakeLeft = Math.Max(0, shakeLeft - seconds);
        Flash = Math.Max(0, Flash - seconds * 2.5);

        for (var i = rings.Count - 1; i >= 0; i--)
        {
            var age = rings[i].Age + seconds;
            if (age > RingDuration)
                rings.RemoveAt(i);
            else
                rings[i] = (rings[i].NodeId, age);
        }
    }

    public void Shake(double amplitude)
    {
        shakeAmplitude = Math.Max(shakeLeft > 0 ? shakeAmplitude : 0, amplitude);
        shakeLeft = ShakeDuration;
    }

    public void Pulse(double strength) => Flash = Math.Max(Flash, Math.Min(1, strength));

    public void Ring(string nodeId) => rings.Add((nodeId, 0));

    public PointF ShakeOffset()
    {
        if (shakeLeft <= 0)
            return PointF.Empty;

        var power = shakeAmplitude * (shakeLeft / ShakeDuration);
        return new PointF(
            (float)((Random.NextDouble() * 2 - 1) * power),
            (float)((Random.NextDouble() * 2 - 1) * power));
    }
}
