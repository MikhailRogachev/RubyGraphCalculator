using RubyGraphCalculator.Core.Contracts;

namespace RubyGraphCalculator.Core.Signals;

/// <summary>How a signal is shown first on the chart.</summary>
public static class SignalView
{
    private const double InitialPeriods = 5.0;

    /// <summary>
    /// The time span the chart shows first: 5 periods of the lowest frequency, but not more than the signal:
    /// min(5 / fmin, duration).
    /// </summary>
    /// <param name="components">1 to 4 sine waves, validated like in <see cref="SignalGenerator.Sum"/>.</param>
    /// <param name="duration">Duration of the signal in seconds, from 0.1 to 20.</param>
    /// <returns>The span in seconds.</returns>
    /// <exception cref="ArgumentException">The components or the duration are invalid.</exception>
    public static double InitialSpan(IReadOnlyList<SineComponent> components, double duration)
    {
        SignalGenerator.ValidateComponents(components);
        LimitCheckGuard.ThrowIfOutOfRange(SignalValidator.CheckDuration(duration), nameof(duration));

        var lowestFrequency = components.Min(component => component.Frequency);

        return Math.Min(InitialPeriods / lowestFrequency, duration);
    }
}
