using RubyGraphCalculator.Core.Angles;
using RubyGraphCalculator.Core.Contracts;
using RubyGraphCalculator.Core.Trigonometry;

namespace RubyGraphCalculator.Core.Signals;

/// <summary>Generates sampled test signals.</summary>
public static class SignalGenerator
{
    // duration · sampleRate can land just below a whole number (0.7 · 44 100 = 30 869.999…);
    // without this epsilon floor() would lose the last sample.
    private const double SampleCountEpsilon = 1e-9;

    // Checking the token on every sample would slow the loop down; 4096 samples take well under a millisecond.
    private const int CancellationCheckInterval = 4096;

    /// <summary>
    /// Generates amplitude · sin(2π · frequency · t + phase), sampled at t = n / sampleRate
    /// for n = 0 … N - 1, where N = floor(duration · sampleRate + 1e-9).
    /// </summary>
    /// <param name="frequency">Frequency in Hz, from 40 to 30 000.</param>
    /// <param name="amplitude">Amplitude, from 0.1 to 5.</param>
    /// <param name="phase">Initial phase.</param>
    /// <param name="sampleRate">Sample rate in Hz, from 1 000 to 192 000.</param>
    /// <param name="duration">Duration in seconds, from 0.1 to 20.</param>
    /// <exception cref="ArgumentException">A value is outside its range, NaN or infinity.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="phase"/> is null.</exception>
    /// <remarks>
    /// Frequencies above the Nyquist frequency (sampleRate / 2) are allowed: the signal is generated
    /// as is and shows aliasing.
    /// </remarks>
    public static Signal Sin(double frequency, double amplitude, Angle phase, int sampleRate, double duration) =>
        Sum([new SineComponent(frequency, amplitude, phase)], sampleRate, duration);

    /// <summary>
    /// Generates the sum of 1 to 4 sine waves, all sampled on one time grid t = n / sampleRate
    /// for n = 0 … N - 1, where N = floor(duration · sampleRate + 1e-9).
    /// </summary>
    /// <param name="components">1 to 4 components; each uses the same ranges as <see cref="Sin"/>.</param>
    /// <param name="sampleRate">Sample rate in Hz, from 1 000 to 192 000.</param>
    /// <param name="duration">Duration in seconds, from 0.1 to 20.</param>
    /// <param name="cancellationToken">Cancels the generation. Arguments are validated first.</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="components"/> is null, empty, has more than 4 elements or a null element,
    /// or a value is outside its range, NaN or infinity.
    /// </exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public static Signal Sum(
        IReadOnlyList<SineComponent> components,
        int sampleRate,
        double duration,
        CancellationToken cancellationToken = default)
    {
        ValidateComponents(components);
        LimitCheckGuard.ThrowIfOutOfRange(SignalValidator.CheckSampleRate(sampleRate), nameof(sampleRate));
        LimitCheckGuard.ThrowIfOutOfRange(SignalValidator.CheckDuration(duration), nameof(duration));

        // Copied into arrays once so the hot loop below reads plain doubles.
        var frequencies = new double[components.Count];
        var amplitudes = new double[components.Count];
        var phases = new double[components.Count];

        for (var k = 0; k < components.Count; k++)
        {
            frequencies[k] = components[k].Frequency;
            amplitudes[k] = components[k].Amplitude;
            phases[k] = components[k].Phase.Radians;
        }

        var count = (int)Math.Floor(duration * sampleRate + SampleCountEpsilon);
        var time = new double[count];
        var values = new double[count];

        // One pass: each sample adds up all components, so no per-component arrays are allocated.
        for (var n = 0; n < count; n++)
        {
            if (n % CancellationCheckInterval == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            time[n] = (double)n / sampleRate;

            var sum = 0.0;

            for (var k = 0; k < frequencies.Length; k++)
            {
                // The phase is computed directly from n, never accumulated. The number of cycles
                // f · n / sampleRate is reduced to its fractional part before multiplying by 2π:
                // 2π · f · t itself reaches millions of radians for long signals and loses precision.
                var fractionalCycles = frequencies[k] * n % sampleRate / sampleRate;
                var angle = Angle.FromRadians(Math.Tau * fractionalCycles + phases[k]);

                sum += amplitudes[k] * Trig.Sin(angle);
            }

            values[n] = sum;
        }

        return new Signal(time, values);
    }

    /// <summary>
    /// Checks the components of a sum: 1 to 4, none null, each frequency and amplitude in range, each phase set.
    /// Shared by <see cref="Sum"/> and <see cref="SignalView.InitialSpan"/>.
    /// </summary>
    /// <exception cref="ArgumentException">The list or one of its components is invalid.</exception>
    internal static void ValidateComponents(IReadOnlyList<SineComponent> components)
    {
        ArgumentNullException.ThrowIfNull(components);

        LimitCheckGuard.ThrowIfInvalid(SignalValidator.CheckComponentCount(components.Count), nameof(components));

        for (var k = 0; k < components.Count; k++)
        {
            var component = components[k]
                ?? throw new ArgumentException($"Component {k} is null.", nameof(components));

            LimitCheckGuard.ThrowIfOutOfRange(
                SignalValidator.CheckFrequency(component.Frequency),
                $"{nameof(components)}[{k}].{nameof(SineComponent.Frequency)}");
            LimitCheckGuard.ThrowIfOutOfRange(
                SignalValidator.CheckAmplitude(component.Amplitude),
                $"{nameof(components)}[{k}].{nameof(SineComponent.Amplitude)}");

            if (component.Phase is null)
            {
                throw new ArgumentNullException($"{nameof(components)}[{k}].{nameof(SineComponent.Phase)}");
            }
        }
    }
}
