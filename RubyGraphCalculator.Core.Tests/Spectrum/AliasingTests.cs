using RubyGraphCalculator.Core.Spectrum;

namespace RubyGraphCalculator.Core.Tests.Spectrum;

[TestFixture]
public sealed class AliasingTests
{
    private const double Tolerance = 1e-9;

    private const double ValidFrequency = 440.0;
    private const int ValidSampleRate = 10000;

    // ===== IsAboveNyquist =====

    [TestCase(5000.0, 10000, false)]
    [TestCase(5000.001, 10000, true)]
    [TestCase(5001.0, 10000, true)]
    [TestCase(4999.0, 10000, false)]
    [TestCase(6000.0, 10000, true)]
    [TestCase(22050.0, 44100, false)]
    [TestCase(22051.0, 44100, true)]
    [TestCase(440.0, 1000, false)]
    [TestCase(30000.0, 192000, false)]
    public void IsAboveNyquist_ReturnsWhetherFrequencyExceedsHalfTheSampleRate(
        double frequency, int sampleRate, bool expected)
    {
        Assert.That(Aliasing.IsAboveNyquist(frequency, sampleRate), Is.EqualTo(expected));
    }

    // An odd sample rate: Nyquist is 22050.5, so integer division (22050) would give wrong answers.
    [TestCase(22050.0, false)]
    [TestCase(22050.5, false)]
    [TestCase(22050.75, true)]
    [TestCase(22051.0, true)]
    public void IsAboveNyquist_OddSampleRate_UsesHalfOfIt(double frequency, bool expected)
    {
        Assert.That(Aliasing.IsAboveNyquist(frequency, 44101), Is.EqualTo(expected));
    }

    // ===== ApparentFrequency =====

    [TestCase(6000.0, 10000, 4000.0)]
    [TestCase(12000.0, 10000, 2000.0)]
    [TestCase(25000.0, 10000, 5000.0)]
    [TestCase(10000.0, 10000, 0.0)]
    [TestCase(22051.0, 44100, 22049.0)]
    [TestCase(6000.5, 10000, 3999.5)]
    public void ApparentFrequency_AboveNyquist_FoldsBack(double frequency, int sampleRate, double expected)
    {
        Assert.That(Aliasing.ApparentFrequency(frequency, sampleRate), Is.EqualTo(expected).Within(Tolerance));
    }

    // Below or at Nyquist the frequency appears where it is.
    [TestCase(3000.0, 10000, 3000.0)]
    [TestCase(5000.0, 10000, 5000.0)]
    [TestCase(40.0, 1000, 40.0)]
    [TestCase(30000.0, 192000, 30000.0)]
    public void ApparentFrequency_AtOrBelowNyquist_Unchanged(double frequency, int sampleRate, double expected)
    {
        Assert.That(Aliasing.ApparentFrequency(frequency, sampleRate), Is.EqualTo(expected).Within(Tolerance));
    }

    [TestCase(22050.0, 22050.0)]
    [TestCase(22050.5, 22050.5)]
    [TestCase(22051.0, 22050.0)]
    [TestCase(30000.0, 14101.0)]
    public void ApparentFrequency_OddSampleRate_FoldsAtHalfOfIt(double frequency, double expected)
    {
        Assert.That(Aliasing.ApparentFrequency(frequency, 44101), Is.EqualTo(expected).Within(Tolerance));
    }

    // ===== IsAtNyquist =====

    // User input like 5000 at 10000 Hz or 22050.5 at 44101 Hz is exact in double.
    [TestCase(5000.0, 10000, true)]
    [TestCase(4999.999, 10000, false)]
    [TestCase(5000.001, 10000, false)]
    [TestCase(22050.5, 44101, true)]
    [TestCase(22050.0, 44101, false)]
    [TestCase(22050.0, 44100, true)]
    [TestCase(440.0, 10000, false)]
    public void IsAtNyquist_TrueOnlyWhenFrequencyIsExactlyHalfTheSampleRate(
        double frequency, int sampleRate, bool expected)
    {
        Assert.That(Aliasing.IsAtNyquist(frequency, sampleRate), Is.EqualTo(expected));
    }

    [TestCase(39.9)]
    [TestCase(30000.1)]
    [TestCase(0.0)]
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    public void IsAtNyquist_InvalidFrequency_ThrowsArgumentException(double frequency)
    {
        Assert.That(() => Aliasing.IsAtNyquist(frequency, ValidSampleRate), Throws.InstanceOf<ArgumentException>());
    }

    [TestCase(999)]
    [TestCase(192001)]
    [TestCase(0)]
    public void IsAtNyquist_InvalidSampleRate_ThrowsArgumentException(int sampleRate)
    {
        Assert.That(() => Aliasing.IsAtNyquist(ValidFrequency, sampleRate), Throws.InstanceOf<ArgumentException>());
    }

    // ===== Invalid input =====

    [TestCase(39.9)]
    [TestCase(30000.1)]
    [TestCase(0.0)]
    [TestCase(-6000.0)]
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(double.NegativeInfinity)]
    public void InvalidFrequency_ThrowsArgumentException(double frequency)
    {
        Assert.Multiple(() =>
        {
            Assert.That(() => Aliasing.IsAboveNyquist(frequency, ValidSampleRate), Throws.InstanceOf<ArgumentException>());
            Assert.That(() => Aliasing.ApparentFrequency(frequency, ValidSampleRate), Throws.InstanceOf<ArgumentException>());
        });
    }

    [TestCase(999)]
    [TestCase(192001)]
    [TestCase(0)]
    [TestCase(-10000)]
    public void InvalidSampleRate_ThrowsArgumentException(int sampleRate)
    {
        Assert.Multiple(() =>
        {
            Assert.That(() => Aliasing.IsAboveNyquist(ValidFrequency, sampleRate), Throws.InstanceOf<ArgumentException>());
            Assert.That(() => Aliasing.ApparentFrequency(ValidFrequency, sampleRate), Throws.InstanceOf<ArgumentException>());
        });
    }
}
