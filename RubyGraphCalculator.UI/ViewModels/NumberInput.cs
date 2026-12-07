using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace RubyGraphCalculator.UI.ViewModels;

/// <summary>
/// Step 1 of input checking, shared by all ViewModels: turns a text into a number or an input error.
/// Always uses the invariant culture: the decimal separator is a dot. Ranges are not checked here.
/// </summary>
public static class NumberInput
{
    private const string CommaError = "Use a dot as the decimal separator";
    private const string NotANumberError = "Enter a number";
    private const string NotAWholeNumberError = "Enter a whole number";

    /// <summary>Parses a finite decimal number; exponent form ("1e3") is allowed.</summary>
    /// <param name="text">The text entered by the user.</param>
    /// <param name="value">The number, or 0 if <paramref name="text"/> is not one.</param>
    /// <param name="error">The input error, or null if <paramref name="text"/> is a number.</param>
    /// <returns>True if <paramref name="text"/> is a finite number.</returns>
    public static bool TryParseNumber(string text, out double value, [NotNullWhen(false)] out string? error)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (text.Contains(','))
        {
            value = 0;
            error = CommaError;
            return false;
        }

        // Float: sign, decimal point, exponent and surrounding white space; no thousands separators.
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value))
        {
            error = null;
            return true;
        }

        value = 0;
        error = NotANumberError;
        return false;
    }

    /// <summary>Parses a whole number: no decimal point and no exponent ("44100.5" and "1e4" are errors).</summary>
    /// <param name="text">The text entered by the user.</param>
    /// <param name="value">The number, or 0 if <paramref name="text"/> is not one.</param>
    /// <param name="error">The input error, or null if <paramref name="text"/> is a whole number.</param>
    /// <returns>True if <paramref name="text"/> is a whole number.</returns>
    public static bool TryParseWholeNumber(string text, out int value, [NotNullWhen(false)] out string? error)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (text.Contains(','))
        {
            value = 0;
            error = CommaError;
            return false;
        }

        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
        {
            error = null;
            return true;
        }

        value = 0;
        error = NotAWholeNumberError;
        return false;
    }
}
