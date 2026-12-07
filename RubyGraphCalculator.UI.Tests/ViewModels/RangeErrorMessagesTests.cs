using RubyGraphCalculator.Core.Contracts;
using RubyGraphCalculator.UI.ViewModels;

namespace RubyGraphCalculator.UI.Tests.ViewModels;

[TestFixture]
public sealed class RangeErrorMessagesTests
{
    // The checks come from SignalValidator, so the bounds are the real Core limits.
    // The expected texts are literal: they are the specification.

    [Test]
    public void Format_Frequency_ReturnsFrequencyMessage()
    {
        var message = RangeErrorMessages.Format(SignalValidator.CheckFrequency(10.0));

        Assert.That(message, Is.EqualTo("Frequency must be between 40 and 30000 Hz"));
    }

    [Test]
    public void Format_Amplitude_ReturnsAmplitudeMessage()
    {
        var message = RangeErrorMessages.Format(SignalValidator.CheckAmplitude(10.0));

        Assert.That(message, Is.EqualTo("Amplitude must be between 0.1 and 5"));
    }

    [Test]
    public void Format_SampleRate_ReturnsSampleRateMessage()
    {
        var message = RangeErrorMessages.Format(SignalValidator.CheckSampleRate(999));

        Assert.That(message, Is.EqualTo("Sample rate must be between 1000 and 192000 Hz"));
    }

    [Test]
    public void Format_Duration_ReturnsDurationMessage()
    {
        var message = RangeErrorMessages.Format(SignalValidator.CheckDuration(0.0));

        Assert.That(message, Is.EqualTo("Duration must be between 0.1 and 20 s"));
    }
}
