using RubyGraphCalculator.Core.Contracts;
using static System.FormattableString;

namespace RubyGraphCalculator.UI.ViewModels;

/// <summary>Builds the range error messages shown under the input fields.</summary>
public static class RangeErrorMessages
{
    /// <summary>
    /// Returns the message for a failed range check, for example "Frequency must be between 40 and 30000 Hz".
    /// </summary>
    /// <param name="check">The result returned by <see cref="SignalValidator"/>.</param>
    /// <returns>The message text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="check"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The checked value has no input field.</exception>
    public static string Format(LimitCheck check)
    {
        ArgumentNullException.ThrowIfNull(check);

        // Invariant: the bounds are written with a dot, whatever the Windows settings.
        return check.Quantity switch
        {
            SignalQuantity.Frequency => Invariant($"Frequency must be between {check.Min} and {check.Max} Hz"),
            SignalQuantity.Amplitude => Invariant($"Amplitude must be between {check.Min} and {check.Max}"),
            SignalQuantity.SampleRate => Invariant($"Sample rate must be between {check.Min} and {check.Max} Hz"),
            SignalQuantity.Duration => Invariant($"Duration must be between {check.Min} and {check.Max} s"),
            _ => throw new ArgumentOutOfRangeException(nameof(check), check.Quantity, "The value has no input field."),
        };
    }
}
