using static System.FormattableString;

namespace RubyGraphCalculator.Core.Contracts;

/// <summary>Turns a failed <see cref="LimitCheck"/> into an exception for Core's own argument checks.</summary>
/// <remarks>
/// The message is for developers and logs only; the UI writes its own texts from the <see cref="LimitCheck"/>.
/// It is formatted with the invariant culture, so the decimal separator is always a dot.
/// </remarks>
internal static class LimitCheckGuard
{
    /// <summary>Throws <see cref="ArgumentOutOfRangeException"/> when <paramref name="check"/> is not valid.</summary>
    public static void ThrowIfOutOfRange(LimitCheck check, string paramName)
    {
        if (!check.IsValid)
        {
            throw new ArgumentOutOfRangeException(paramName, check.Value, FormatMessage(check));
        }
    }

    /// <summary>Throws <see cref="ArgumentException"/> when <paramref name="check"/> is not valid.</summary>
    public static void ThrowIfInvalid(LimitCheck check, string paramName)
    {
        if (!check.IsValid)
        {
            throw new ArgumentException(FormatMessage(check), paramName);
        }
    }

    private static string FormatMessage(LimitCheck check) =>
        Invariant($"{check.Quantity} must be between {check.Min} and {check.Max}, but was {check.Value}.");
}
