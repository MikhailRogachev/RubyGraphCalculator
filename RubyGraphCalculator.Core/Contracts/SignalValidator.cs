namespace RubyGraphCalculator.Core.Contracts;

/// <summary>
/// Checks input values against <see cref="SignalLimits"/>. All bounds are inclusive;
/// NaN and infinity are never valid. Returns data only, never a message text.
/// </summary>
public static class SignalValidator
{
    /// <summary>Checks a signal frequency in Hz.</summary>
    public static LimitCheck CheckFrequency(double frequency) =>
        new(SignalQuantity.Frequency, frequency, SignalLimits.MinFrequency, SignalLimits.MaxFrequency);

    /// <summary>Checks a signal amplitude.</summary>
    public static LimitCheck CheckAmplitude(double amplitude) =>
        new(SignalQuantity.Amplitude, amplitude, SignalLimits.MinAmplitude, SignalLimits.MaxAmplitude);

    /// <summary>Checks a sample rate in Hz.</summary>
    public static LimitCheck CheckSampleRate(int sampleRate) =>
        new(SignalQuantity.SampleRate, sampleRate, SignalLimits.MinSampleRate, SignalLimits.MaxSampleRate);

    /// <summary>Checks a signal duration in seconds.</summary>
    public static LimitCheck CheckDuration(double duration) =>
        new(SignalQuantity.Duration, duration, SignalLimits.MinDuration, SignalLimits.MaxDuration);

    /// <summary>Checks the number of components in a sum of sine waves.</summary>
    public static LimitCheck CheckComponentCount(int count) =>
        new(SignalQuantity.ComponentCount, count, SignalLimits.MinComponents, SignalLimits.MaxComponents);
}
