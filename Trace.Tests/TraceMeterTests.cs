namespace Trace.Tests;

public class TraceMeterTests
{
    [Test]
    public void NewMeter_IsZeroAndNotCaught()
    {
        var meter = new TraceMeter();

        Assert.That(meter.Value, Is.EqualTo(0));
        Assert.That(meter.IsCaught, Is.False);
    }

    [Test]
    public void Add_IncreasesValue()
    {
        var meter = new TraceMeter();

        meter.Add(12.5);

        Assert.That(meter.Value, Is.EqualTo(12.5).Within(1e-9));
    }

    [Test]
    public void Add_DoesNotExceedMaximum_AndMeansCaught()
    {
        var meter = new TraceMeter();

        meter.Add(GameRules.MaxTrace + 50);

        Assert.That(meter.Value, Is.EqualTo(GameRules.MaxTrace));
        Assert.That(meter.IsCaught, Is.True);
    }

    [Test]
    public void Reduce_DecreasesValue_ButNotBelowZero()
    {
        var meter = new TraceMeter();
        meter.Add(10);

        meter.Reduce(4);
        Assert.That(meter.Value, Is.EqualTo(6).Within(1e-9));

        meter.Reduce(100);
        Assert.That(meter.Value, Is.EqualTo(0));
    }

    [Test]
    public void NegativeAmounts_Throw()
    {
        var meter = new TraceMeter();

        Assert.Throws<ArgumentOutOfRangeException>(() => meter.Add(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => meter.Reduce(-1));
    }
}
