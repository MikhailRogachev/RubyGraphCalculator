using RubyGraphCalculator.UI.ViewModels;

namespace RubyGraphCalculator.UI.Tests.ViewModels;

[TestFixture]
public sealed class NumberInputTests
{
    // ===== TryParseNumber =====

    [TestCase("440", 440.0)]
    [TestCase("0.5", 0.5)]
    [TestCase("-90", -90.0)]
    [TestCase("1e3", 1000.0)]
    [TestCase("2.5E-1", 0.25)]
    public void TryParseNumber_Number_ReturnsValue(string text, double expected)
    {
        var parsed = NumberInput.TryParseNumber(text, out var value, out var error);

        Assert.Multiple(() =>
        {
            Assert.That(parsed, Is.True);
            Assert.That(value, Is.EqualTo(expected));
            Assert.That(error, Is.Null);
        });
    }

    [TestCase("0,5", "Use a dot as the decimal separator")]
    [TestCase("1,000", "Use a dot as the decimal separator")]
    [TestCase("abc", "Enter a number")]
    [TestCase("NaN", "Enter a number")]
    [TestCase("Infinity", "Enter a number")]
    [TestCase("-Infinity", "Enter a number")]
    public void TryParseNumber_NotANumber_ReturnsError(string text, string expectedError)
    {
        var parsed = NumberInput.TryParseNumber(text, out _, out var error);

        Assert.Multiple(() =>
        {
            Assert.That(parsed, Is.False);
            Assert.That(error, Is.EqualTo(expectedError));
        });
    }

    // ===== TryParseWholeNumber =====

    [TestCase("44100", 44100)]
    [TestCase("1000", 1000)]
    [TestCase("0", 0)]
    [TestCase("-5", -5)]
    public void TryParseWholeNumber_WholeNumber_ReturnsValue(string text, int expected)
    {
        var parsed = NumberInput.TryParseWholeNumber(text, out var value, out var error);

        Assert.Multiple(() =>
        {
            Assert.That(parsed, Is.True);
            Assert.That(value, Is.EqualTo(expected));
            Assert.That(error, Is.Null);
        });
    }

    [TestCase("44100.5", "Enter a whole number")]
    [TestCase("44100.0", "Enter a whole number")]
    [TestCase("1e4", "Enter a whole number")]
    [TestCase("abc", "Enter a whole number")]
    [TestCase("44100,5", "Use a dot as the decimal separator")]
    public void TryParseWholeNumber_NotAWholeNumber_ReturnsError(string text, string expectedError)
    {
        var parsed = NumberInput.TryParseWholeNumber(text, out _, out var error);

        Assert.Multiple(() =>
        {
            Assert.That(parsed, Is.False);
            Assert.That(error, Is.EqualTo(expectedError));
        });
    }
}
