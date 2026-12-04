namespace RubyGraphCalculator.Core.Contracts;

/// <summary>
/// Result of checking one input value against its inclusive bounds.
/// Carries data only: the UI builds the message text from it.
/// </summary>
/// <param name="Quantity">Which value was checked.</param>
/// <param name="Value">The checked value.</param>
/// <param name="Min">Lower inclusive bound.</param>
/// <param name="Max">Upper inclusive bound.</param>
public sealed record LimitCheck(SignalQuantity Quantity, double Value, double Min, double Max)
{
    /// <summary>
    /// True when <see cref="Value"/> lies within [<see cref="Min"/>, <see cref="Max"/>].
    /// Computed, so a result can never contradict its own data. NaN is never valid,
    /// because every comparison with NaN is false.
    /// </summary>
    public bool IsValid => Value >= Min && Value <= Max;
}
