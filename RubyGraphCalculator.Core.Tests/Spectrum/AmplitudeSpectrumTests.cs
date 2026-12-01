using RubyGraphCalculator.Core.Spectrum;

namespace RubyGraphCalculator.Core.Tests.Spectrum;

[TestFixture]
public sealed class AmplitudeSpectrumTests
{
    [Test]
    public void Constructor_StoresAllValues()
    {
        var frequencies = new[] { 0.0, 250.0, 500.0 };
        var amplitudes = new[] { 1.0, 2.0, 3.0 };

        var spectrum = new AmplitudeSpectrum(frequencies, amplitudes, 500.0);

        Assert.Multiple(() =>
        {
            Assert.That(spectrum.Frequencies, Is.SameAs(frequencies));
            Assert.That(spectrum.Amplitudes, Is.SameAs(amplitudes));
            Assert.That(spectrum.NyquistFrequency, Is.EqualTo(500.0));
        });
    }

    [Test]
    public void Constructor_NullFrequencies_ThrowsArgumentNullException()
    {
        Assert.That(() => new AmplitudeSpectrum(null!, [1.0], 500.0), Throws.ArgumentNullException);
    }

    [Test]
    public void Constructor_NullAmplitudes_ThrowsArgumentNullException()
    {
        Assert.That(() => new AmplitudeSpectrum([0.0], null!, 500.0), Throws.ArgumentNullException);
    }

    [Test]
    public void Constructor_DifferentLengths_ThrowsArgumentException()
    {
        Assert.That(() => new AmplitudeSpectrum([0.0, 500.0], [1.0], 500.0), Throws.ArgumentException);
    }
}
