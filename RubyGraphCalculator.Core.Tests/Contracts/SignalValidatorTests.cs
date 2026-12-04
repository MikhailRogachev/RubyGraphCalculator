using RubyGraphCalculator.Core.Contracts;

namespace RubyGraphCalculator.Core.Tests.Contracts;

/// <remarks>
/// The bounds are literal values on purpose: the tests are an independent specification
/// and must not read them from <see cref="SignalLimits"/>.
/// </remarks>
[TestFixture]
public sealed class SignalValidatorTests
{
    private static readonly double[] NonFiniteValues =
        [double.NaN, double.PositiveInfinity, double.NegativeInfinity];

    // Frequency: 40–30 000 Hz

    [TestCase(40.0)]
    [TestCase(440.0)]
    [TestCase(1000.5)]
    [TestCase(30000.0)]
    public void CheckFrequency_InsideRangeOrOnBound_IsValid(double frequency)
    {
        var result = SignalValidator.CheckFrequency(frequency);

        AssertCheck(result, SignalQuantity.Frequency, frequency, 40.0, 30000.0, isValid: true);
    }

    [TestCase(39.999)]
    [TestCase(30000.001)]
    [TestCase(0.0)]
    [TestCase(-440.0)]
    public void CheckFrequency_OutsideRange_IsInvalid(double frequency)
    {
        var result = SignalValidator.CheckFrequency(frequency);

        AssertCheck(result, SignalQuantity.Frequency, frequency, 40.0, 30000.0, isValid: false);
    }

    [TestCaseSource(nameof(NonFiniteValues))]
    public void CheckFrequency_NotFinite_IsInvalid(double frequency)
    {
        var result = SignalValidator.CheckFrequency(frequency);

        AssertCheck(result, SignalQuantity.Frequency, frequency, 40.0, 30000.0, isValid: false);
    }

    // Amplitude: 0.1–5

    [TestCase(0.1)]
    [TestCase(1.0)]
    [TestCase(2.5)]
    [TestCase(5.0)]
    public void CheckAmplitude_InsideRangeOrOnBound_IsValid(double amplitude)
    {
        var result = SignalValidator.CheckAmplitude(amplitude);

        AssertCheck(result, SignalQuantity.Amplitude, amplitude, 0.1, 5.0, isValid: true);
    }

    [TestCase(0.099)]
    [TestCase(5.001)]
    [TestCase(0.0)]
    [TestCase(-1.0)]
    public void CheckAmplitude_OutsideRange_IsInvalid(double amplitude)
    {
        var result = SignalValidator.CheckAmplitude(amplitude);

        AssertCheck(result, SignalQuantity.Amplitude, amplitude, 0.1, 5.0, isValid: false);
    }

    [TestCaseSource(nameof(NonFiniteValues))]
    public void CheckAmplitude_NotFinite_IsInvalid(double amplitude)
    {
        var result = SignalValidator.CheckAmplitude(amplitude);

        AssertCheck(result, SignalQuantity.Amplitude, amplitude, 0.1, 5.0, isValid: false);
    }

    // Sample rate: 1 000–192 000 Hz

    [TestCase(1000)]
    [TestCase(10000)]
    [TestCase(44100)]
    [TestCase(192000)]
    public void CheckSampleRate_InsideRangeOrOnBound_IsValid(int sampleRate)
    {
        var result = SignalValidator.CheckSampleRate(sampleRate);

        AssertCheck(result, SignalQuantity.SampleRate, sampleRate, 1000.0, 192000.0, isValid: true);
    }

    [TestCase(999)]
    [TestCase(192001)]
    [TestCase(0)]
    [TestCase(-10000)]
    [TestCase(int.MinValue)]
    [TestCase(int.MaxValue)]
    public void CheckSampleRate_OutsideRange_IsInvalid(int sampleRate)
    {
        var result = SignalValidator.CheckSampleRate(sampleRate);

        AssertCheck(result, SignalQuantity.SampleRate, sampleRate, 1000.0, 192000.0, isValid: false);
    }

    // Duration: 0.1–20 s

    [TestCase(0.1)]
    [TestCase(1.0)]
    [TestCase(12.5)]
    [TestCase(20.0)]
    public void CheckDuration_InsideRangeOrOnBound_IsValid(double duration)
    {
        var result = SignalValidator.CheckDuration(duration);

        AssertCheck(result, SignalQuantity.Duration, duration, 0.1, 20.0, isValid: true);
    }

    [TestCase(0.099)]
    [TestCase(20.001)]
    [TestCase(0.0)]
    [TestCase(-1.0)]
    public void CheckDuration_OutsideRange_IsInvalid(double duration)
    {
        var result = SignalValidator.CheckDuration(duration);

        AssertCheck(result, SignalQuantity.Duration, duration, 0.1, 20.0, isValid: false);
    }

    [TestCaseSource(nameof(NonFiniteValues))]
    public void CheckDuration_NotFinite_IsInvalid(double duration)
    {
        var result = SignalValidator.CheckDuration(duration);

        AssertCheck(result, SignalQuantity.Duration, duration, 0.1, 20.0, isValid: false);
    }

    // Number of components: 1–4

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public void CheckComponentCount_InsideRangeOrOnBound_IsValid(int count)
    {
        var result = SignalValidator.CheckComponentCount(count);

        AssertCheck(result, SignalQuantity.ComponentCount, count, 1.0, 4.0, isValid: true);
    }

    [TestCase(0)]
    [TestCase(5)]
    [TestCase(-1)]
    [TestCase(int.MinValue)]
    [TestCase(int.MaxValue)]
    public void CheckComponentCount_OutsideRange_IsInvalid(int count)
    {
        var result = SignalValidator.CheckComponentCount(count);

        AssertCheck(result, SignalQuantity.ComponentCount, count, 1.0, 4.0, isValid: false);
    }

    private const double Tolerance = 1e-9;

    // NaN is checked with Is.NaN, because NaN is never equal to itself.
    // NUnit compares infinities exactly, even with a tolerance.
    private static void AssertCheck(
        LimitCheck result, SignalQuantity quantity, double value, double min, double max, bool isValid)
    {
        Assert.Multiple(() =>
        {
            Assert.That(result.Quantity, Is.EqualTo(quantity));
            Assert.That(result.Value, double.IsNaN(value) ? Is.NaN : Is.EqualTo(value).Within(Tolerance));
            Assert.That(result.Min, Is.EqualTo(min).Within(Tolerance));
            Assert.That(result.Max, Is.EqualTo(max).Within(Tolerance));
            Assert.That(result.IsValid, Is.EqualTo(isValid));
        });
    }
}
