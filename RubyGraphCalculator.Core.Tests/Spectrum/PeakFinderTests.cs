using RubyGraphCalculator.Core.Spectrum;

namespace RubyGraphCalculator.Core.Tests.Spectrum;

// Spectra are built by hand: point k is at k · 100 Hz, the last point is the Nyquist frequency.
[TestFixture]
public sealed class PeakFinderTests
{
    private const double Step = 100.0;

    private static AmplitudeSpectrum Spectrum(params double[] amplitudes)
    {
        var frequencies = Enumerable.Range(0, amplitudes.Length).Select(k => k * Step).ToArray();
        return new AmplitudeSpectrum(frequencies, amplitudes, frequencies[^1]);
    }

    // ===== Which points are peaks =====

    [Test]
    public void Find_OneClearPeakInTheMiddle_ReturnsIt()
    {
        var peaks = PeakFinder.Find(Spectrum(0.0, 0.0, 2.0, 0.0, 0.0));

        Assert.That(peaks, Is.EqualTo(new[] { new SpectrumPeak(200.0, 2.0) }));
    }

    // The first point (0 Hz) has only a right neighbour.
    [Test]
    public void Find_PeakAtFirstPoint_ReturnsIt()
    {
        var peaks = PeakFinder.Find(Spectrum(2.0, 0.5, 0.0, 0.0, 0.0));

        Assert.That(peaks, Is.EqualTo(new[] { new SpectrumPeak(0.0, 2.0) }));
    }

    // The last point (Nyquist) has only a left neighbour.
    [Test]
    public void Find_PeakAtLastPoint_ReturnsIt()
    {
        var peaks = PeakFinder.Find(Spectrum(0.0, 0.0, 0.0, 0.5, 2.0));

        Assert.That(peaks, Is.EqualTo(new[] { new SpectrumPeak(400.0, 2.0) }));
    }

    [Test]
    public void Find_FlatTopOfTwoEqualPoints_ReturnsOnlyTheLeftOne()
    {
        var peaks = PeakFinder.Find(Spectrum(0.0, 3.0, 3.0, 0.0, 0.0));

        Assert.That(peaks, Is.EqualTo(new[] { new SpectrumPeak(100.0, 3.0) }));
    }

    // The last point equals its left neighbour, so it is not a peak: the left point of the flat top is.
    [Test]
    public void Find_FlatTopAtTheEnd_ReturnsOnlyTheLeftOne()
    {
        var peaks = PeakFinder.Find(Spectrum(0.0, 0.0, 0.0, 3.0, 3.0));

        Assert.That(peaks, Is.EqualTo(new[] { new SpectrumPeak(300.0, 3.0) }));
    }

    // 3.0 at 200 Hz is lower than its left neighbour and higher than its right one.
    [Test]
    public void Find_FallingEdge_IsNotAPeak()
    {
        var peaks = PeakFinder.Find(Spectrum(0.0, 5.0, 3.0, 1.0, 0.0));

        Assert.That(peaks, Is.EqualTo(new[] { new SpectrumPeak(100.0, 5.0) }));
    }

    // 3.0 at 300 Hz is higher than its left neighbour and lower than its right one.
    [Test]
    public void Find_RisingEdge_IsNotAPeak()
    {
        var peaks = PeakFinder.Find(Spectrum(0.0, 1.0, 2.0, 3.0, 5.0, 0.0));

        Assert.That(peaks, Is.EqualTo(new[] { new SpectrumPeak(400.0, 5.0) }));
    }

    // Spectral leakage: the main peak with lower neighbours on both sides is one peak, not three.
    [Test]
    public void Find_LeakageAroundMainPeak_ReturnsOnePeak()
    {
        var peaks = PeakFinder.Find(Spectrum(0.0, 0.1, 0.6, 1.0, 0.7, 0.2, 0.0));

        Assert.That(peaks, Is.EqualTo(new[] { new SpectrumPeak(300.0, 1.0) }));
    }

    // ===== Threshold: strictly above 10 % of the largest amplitude =====

    [Test]
    public void Find_PeakAtExactlyTenPercent_IsExcluded()
    {
        var peaks = PeakFinder.Find(Spectrum(0.0, 10.0, 0.0, 1.0, 0.0));

        Assert.That(peaks, Is.EqualTo(new[] { new SpectrumPeak(100.0, 10.0) }));
    }

    [Test]
    public void Find_PeakJustAboveTenPercent_IsIncluded()
    {
        var peaks = PeakFinder.Find(Spectrum(0.0, 10.0, 0.0, 1.0001, 0.0));

        Assert.That(peaks, Is.EqualTo(new[] { new SpectrumPeak(100.0, 10.0), new SpectrumPeak(300.0, 1.0001) }));
    }

    // ===== At most 4, ordered =====

    [Test]
    public void Find_MoreThanFourPeaks_ReturnsTheFourLargest()
    {
        var peaks = PeakFinder.Find(Spectrum(0.0, 2.0, 0.0, 5.0, 0.0, 3.0, 0.0, 4.0, 0.0, 6.0, 0.0));

        Assert.That(peaks, Is.EqualTo(new[]
        {
            new SpectrumPeak(900.0, 6.0),
            new SpectrumPeak(300.0, 5.0),
            new SpectrumPeak(700.0, 4.0),
            new SpectrumPeak(500.0, 3.0),
        }));
    }

    [Test]
    public void Find_SeveralPeaks_LargestFirst()
    {
        var peaks = PeakFinder.Find(Spectrum(0.0, 2.0, 0.0, 5.0, 0.0, 3.0, 0.0));

        Assert.That(peaks, Is.EqualTo(new[]
        {
            new SpectrumPeak(300.0, 5.0),
            new SpectrumPeak(500.0, 3.0),
            new SpectrumPeak(100.0, 2.0),
        }));
    }

    [Test]
    public void Find_EqualAmplitudes_LowerFrequencyFirst()
    {
        var peaks = PeakFinder.Find(Spectrum(0.0, 1.0, 0.0, 4.0, 0.0, 4.0, 0.0, 4.0, 0.0));

        Assert.That(peaks, Is.EqualTo(new[]
        {
            new SpectrumPeak(300.0, 4.0),
            new SpectrumPeak(500.0, 4.0),
            new SpectrumPeak(700.0, 4.0),
            new SpectrumPeak(100.0, 1.0),
        }));
    }

    // Five equal peaks: the cut to 4 keeps the lowest frequencies.
    [Test]
    public void Find_FiveEqualPeaks_KeepsTheFourLowestFrequencies()
    {
        var peaks = PeakFinder.Find(Spectrum(0.0, 4.0, 0.0, 4.0, 0.0, 4.0, 0.0, 4.0, 0.0, 4.0, 0.0));

        Assert.That(peaks.Select(peak => peak.Frequency), Is.EqualTo(new[] { 100.0, 300.0, 500.0, 700.0 }));
    }

    // ===== A missing neighbour counts as lower =====

    // The first point has no left neighbour: a flat top that starts at 0 Hz still gets one peak there.
    [Test]
    public void Find_FlatTopAtTheStart_ReturnsOnePeakAtZeroHz()
    {
        var peaks = PeakFinder.Find(Spectrum(3.0, 3.0, 0.0, 0.0));

        Assert.That(peaks, Is.EqualTo(new[] { new SpectrumPeak(0.0, 3.0) }));
    }

    [Test]
    public void Find_FlatTopOfThreeEqualPoints_ReturnsOnlyTheLeftmost()
    {
        var peaks = PeakFinder.Find(Spectrum(0.0, 2.0, 2.0, 2.0, 0.0));

        Assert.That(peaks, Is.EqualTo(new[] { new SpectrumPeak(100.0, 2.0) }));
    }

    [Test]
    public void Find_FlatNonZeroSpectrum_ReturnsOnePeakAtZeroHz()
    {
        var peaks = PeakFinder.Find(Spectrum(1.0, 1.0, 1.0));

        Assert.That(peaks, Is.EqualTo(new[] { new SpectrumPeak(0.0, 1.0) }));
    }

    [Test]
    public void Find_TwoPointsFirstHigher_ReturnsPeakAtZeroHz()
    {
        var peaks = PeakFinder.Find(Spectrum(2.0, 0.5));

        Assert.That(peaks, Is.EqualTo(new[] { new SpectrumPeak(0.0, 2.0) }));
    }

    [Test]
    public void Find_TwoPointsLastHigher_ReturnsPeakAtLastPoint()
    {
        var peaks = PeakFinder.Find(Spectrum(0.5, 2.0));

        Assert.That(peaks, Is.EqualTo(new[] { new SpectrumPeak(100.0, 2.0) }));
    }

    // ===== No peaks, null =====

    [Test]
    public void Find_AllZeros_ReturnsEmpty()
    {
        var peaks = PeakFinder.Find(Spectrum(0.0, 0.0, 0.0, 0.0, 0.0));

        Assert.That(peaks, Is.Empty);
    }

    [Test]
    public void Find_Null_ThrowsArgumentNullException()
    {
        Assert.That(() => PeakFinder.Find(null!), Throws.ArgumentNullException);
    }
}
