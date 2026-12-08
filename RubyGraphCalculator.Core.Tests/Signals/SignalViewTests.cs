using RubyGraphCalculator.Core.Angles;
using RubyGraphCalculator.Core.Signals;

namespace RubyGraphCalculator.Core.Tests.Signals;

[TestFixture]
public sealed class SignalViewTests
{
    private const double Tolerance = 1e-9;

    private static SineComponent Component(double frequency, double amplitude = 1.0) =>
        new(frequency, amplitude, Angle.FromDegrees(0));

    // ===== Five periods of the lowest frequency, but not more than the signal =====

    [TestCase(40.0, 20.0, 0.125)]
    [TestCase(440.0, 1.0, 5.0 / 440.0)]
    [TestCase(1000.0, 1.0, 0.005)]
    [TestCase(30000.0, 0.1, 5.0 / 30000.0)]
    public void InitialSpan_OneComponent_IsFivePeriods(double frequency, double duration, double expected)
    {
        var span = SignalView.InitialSpan([Component(frequency)], duration);

        Assert.That(span, Is.EqualTo(expected).Within(Tolerance));
    }

    [TestCase(40.0, 0.1)]
    [TestCase(45.0, 0.1)]
    public void InitialSpan_SignalShorterThanFivePeriods_IsWholeSignal(double frequency, double duration)
    {
        var span = SignalView.InitialSpan([Component(frequency)], duration);

        Assert.That(span, Is.EqualTo(duration).Within(Tolerance));
    }

    // 5 / 50 Hz = 0.1 s: exactly the whole signal.
    [Test]
    public void InitialSpan_FivePeriodsEqualDuration_IsDuration()
    {
        var span = SignalView.InitialSpan([Component(50.0)], 0.1);

        Assert.That(span, Is.EqualTo(0.1).Within(Tolerance));
    }

    [Test]
    public void InitialSpan_TwoComponents_UsesLowestFrequency()
    {
        var span = SignalView.InitialSpan([Component(440.0), Component(1000.0)], 1.0);

        Assert.That(span, Is.EqualTo(5.0 / 440.0).Within(Tolerance));
    }

    [TestCase(440.0, 1000.0, 3000.0, 250.0)]
    [TestCase(250.0, 440.0, 1000.0, 3000.0)]
    [TestCase(3000.0, 1000.0, 440.0, 250.0)]
    [TestCase(1000.0, 250.0, 3000.0, 440.0)]
    public void InitialSpan_FourComponents_LowestFrequencyWinsRegardlessOfOrder(
        double f1, double f2, double f3, double f4)
    {
        var span = SignalView.InitialSpan(
            [Component(f1), Component(f2), Component(f3), Component(f4)], 1.0);

        Assert.That(span, Is.EqualTo(0.02).Within(Tolerance));
    }

    // The amplitude does not matter: only the frequency defines the period.
    [Test]
    public void InitialSpan_LowestFrequencyHasSmallestAmplitude_StillUsesIt()
    {
        var span = SignalView.InitialSpan([Component(1000.0, 5.0), Component(100.0, 0.1)], 1.0);

        Assert.That(span, Is.EqualTo(0.05).Within(Tolerance));
    }

    // ===== Invalid input =====

    [Test]
    public void InitialSpan_NullComponents_ThrowsArgumentException()
    {
        Assert.That(
            () => SignalView.InitialSpan(null!, 1.0),
            Throws.InstanceOf<ArgumentException>());
    }

    [TestCase(0)]
    [TestCase(5)]
    public void InitialSpan_InvalidComponentCount_ThrowsArgumentException(int count)
    {
        var components = Enumerable.Range(0, count).Select(_ => Component(440.0)).ToArray();

        Assert.That(
            () => SignalView.InitialSpan(components, 1.0),
            Throws.InstanceOf<ArgumentException>());
    }

    [Test]
    public void InitialSpan_NullComponentInList_ThrowsArgumentException()
    {
        Assert.That(
            () => SignalView.InitialSpan([Component(440.0), null!], 1.0),
            Throws.InstanceOf<ArgumentException>());
    }

    [TestCase(39.999)]
    [TestCase(30000.001)]
    [TestCase(0.0)]
    [TestCase(-440.0)]
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    public void InitialSpan_InvalidFrequency_ThrowsArgumentException(double frequency)
    {
        Assert.That(
            () => SignalView.InitialSpan([Component(440.0), Component(frequency)], 1.0),
            Throws.InstanceOf<ArgumentException>());
    }

    [TestCase(0.0)]
    [TestCase(5.001)]
    [TestCase(double.NaN)]
    public void InitialSpan_InvalidAmplitude_ThrowsArgumentException(double amplitude)
    {
        Assert.That(
            () => SignalView.InitialSpan([Component(440.0, amplitude)], 1.0),
            Throws.InstanceOf<ArgumentException>());
    }

    [TestCase(0.0)]
    [TestCase(0.099)]
    [TestCase(20.001)]
    [TestCase(-1.0)]
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    public void InitialSpan_InvalidDuration_ThrowsArgumentException(double duration)
    {
        Assert.That(
            () => SignalView.InitialSpan([Component(440.0)], duration),
            Throws.InstanceOf<ArgumentException>());
    }
}
