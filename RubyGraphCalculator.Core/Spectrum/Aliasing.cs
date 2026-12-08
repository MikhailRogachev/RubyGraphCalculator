using RubyGraphCalculator.Core.Contracts;

namespace RubyGraphCalculator.Core.Spectrum;

/// <summary>Where a sampled frequency appears in the spectrum (aliasing above the Nyquist frequency).</summary>
public static class Aliasing
{
    /// <summary>
    /// True only when <paramref name="frequency"/> is exactly sampleRate / 2. The samples of such a sine are
    /// A·sin(πn + phase): at 0° all are 0, at 90° they alternate ±A.
    /// </summary>
    /// <param name="frequency">Frequency in Hz, from 40 to 30 000.</param>
    /// <param name="sampleRate">Sample rate in Hz, from 1 000 to 192 000.</param>
    /// <exception cref="ArgumentException">A value is outside its range, NaN or infinity.</exception>
    public static bool IsAtNyquist(double frequency, int sampleRate)
    {
        Validate(frequency, sampleRate);

        // Exact comparison on purpose: sampleRate / 2.0 is exact in double (an int halved), and so is user input
        // like 5000 or 22050.5. A tolerance would also warn for 4999.999 Hz, whose samples do not repeat.
        return frequency == sampleRate / 2.0;
    }

    /// <summary>True when <paramref name="frequency"/> is above sampleRate / 2; exactly at Nyquist → false.</summary>
    /// <param name="frequency">Frequency in Hz, from 40 to 30 000.</param>
    /// <param name="sampleRate">Sample rate in Hz, from 1 000 to 192 000.</param>
    /// <exception cref="ArgumentException">A value is outside its range, NaN or infinity.</exception>
    public static bool IsAboveNyquist(double frequency, int sampleRate)
    {
        Validate(frequency, sampleRate);

        // 2.0, not 2: an odd sample rate has a fractional Nyquist frequency (44 101 Hz → 22 050.5 Hz).
        return frequency > sampleRate / 2.0;
    }

    /// <summary>
    /// The frequency at which <paramref name="frequency"/> appears in the spectrum, from 0 to sampleRate / 2:
    /// r = frequency mod sampleRate; r if r ≤ sampleRate / 2, otherwise sampleRate − r.
    /// </summary>
    /// <param name="frequency">Frequency in Hz, from 40 to 30 000.</param>
    /// <param name="sampleRate">Sample rate in Hz, from 1 000 to 192 000.</param>
    /// <exception cref="ArgumentException">A value is outside its range, NaN or infinity.</exception>
    public static double ApparentFrequency(double frequency, int sampleRate)
    {
        Validate(frequency, sampleRate);

        // Sampling cannot tell frequency from frequency ± k · sampleRate, so only the remainder matters.
        // Above Nyquist the remainder is mirrored: it appears at sampleRate − r.
        var remainder = frequency % sampleRate;

        return remainder <= sampleRate / 2.0 ? remainder : sampleRate - remainder;
    }

    private static void Validate(double frequency, int sampleRate)
    {
        LimitCheckGuard.ThrowIfOutOfRange(SignalValidator.CheckFrequency(frequency), nameof(frequency));
        LimitCheckGuard.ThrowIfOutOfRange(SignalValidator.CheckSampleRate(sampleRate), nameof(sampleRate));
    }
}
