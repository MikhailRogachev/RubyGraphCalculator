using RubyGraphCalculator.Core.Angles;
using RubyGraphCalculator.Core.Signals;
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

    // ===== Side lobes: peaks closer than 3 / signalDuration Hz to a taken peak are dropped =====

    // Hand-made spectra for the side lobe rule: point k is at k Hz. With signalDuration 1 the separation is 3 Hz.
    private static AmplitudeSpectrum OneHertzSpectrum(params double[] amplitudes)
    {
        var frequencies = Enumerable.Range(0, amplitudes.Length).Select(k => (double)k).ToArray();
        return new AmplitudeSpectrum(frequencies, amplitudes, frequencies[^1]);
    }

    /// <summary>A sine of 550 Hz, amplitude 1, 0°, 10 000 Hz, 1 s: 10 000 samples zero-padded to 16 384.</summary>
    private static AmplitudeSpectrum RealSineSpectrum() =>
        Fft.Compute(SignalGenerator.Sin(550.0, 1.0, Angle.FromDegrees(0), 10000, 1.0).Values, 10000);

    [Test]
    public void Find_RealSineWithSignalDuration_ReturnsExactlyOnePeakNearItsFrequency()
    {
        var spectrum = RealSineSpectrum();

        var peaks = PeakFinder.Find(spectrum, signalDuration: 1.0);

        // One spectrum step is 10000 / 16384 ≈ 0.61 Hz.
        Assert.That(peaks, Has.Count.EqualTo(1));
        Assert.That(peaks[0].Frequency, Is.EqualTo(550.0).Within(10000.0 / 16384.0));
    }

    // Documents why the rule exists: zero-padding gives side lobes above 10 % of the main peak.
    [Test]
    public void Find_RealSineWithoutSignalDuration_ReturnsSideLobesToo()
    {
        var peaks = PeakFinder.Find(RealSineSpectrum());

        Assert.That(peaks, Has.Count.GreaterThan(1));
    }

    [Test]
    public void Find_SmallerPeakTwoHertzFromLarger_IsDropped()
    {
        var spectrum = OneHertzSpectrum(0.0, 0.0, 5.0, 0.0, 2.0, 0.0, 0.0, 0.0);

        var peaks = PeakFinder.Find(spectrum, signalDuration: 1.0);

        Assert.That(peaks, Is.EqualTo(new[] { new SpectrumPeak(2.0, 5.0) }));
    }

    [Test]
    public void Find_SmallerPeakFourHertzFromLarger_IsKept()
    {
        var spectrum = OneHertzSpectrum(0.0, 0.0, 5.0, 0.0, 0.0, 0.0, 2.0, 0.0, 0.0);

        var peaks = PeakFinder.Find(spectrum, signalDuration: 1.0);

        Assert.That(peaks, Is.EqualTo(new[] { new SpectrumPeak(2.0, 5.0), new SpectrumPeak(6.0, 2.0) }));
    }

    // Exactly 3 Hz away is not closer than 3 Hz.
    [Test]
    public void Find_SmallerPeakExactlySeparationAway_IsKept()
    {
        var spectrum = OneHertzSpectrum(0.0, 0.0, 5.0, 0.0, 0.0, 2.0, 0.0, 0.0);

        var peaks = PeakFinder.Find(spectrum, signalDuration: 1.0);

        Assert.That(peaks, Is.EqualTo(new[] { new SpectrumPeak(2.0, 5.0), new SpectrumPeak(5.0, 2.0) }));
    }

    // 12 Hz is 2 Hz from 10 Hz and dropped; 14 Hz is 2 Hz from the dropped 12 Hz but 4 Hz from 10 Hz, so kept.
    [Test]
    public void Find_DroppedPeak_DoesNotBlockAThirdPeakFarFromTheLarger()
    {
        var amplitudes = new double[20];
        amplitudes[10] = 5.0;
        amplitudes[12] = 3.0;
        amplitudes[14] = 2.0;

        var peaks = PeakFinder.Find(OneHertzSpectrum(amplitudes), signalDuration: 1.0);

        Assert.That(peaks, Is.EqualTo(new[] { new SpectrumPeak(10.0, 5.0), new SpectrumPeak(14.0, 2.0) }));
    }

    // Largest first: 12 Hz (5) is taken, then 14 Hz (4) and 10 Hz (3) are both 2 Hz from it and dropped.
    // Going by frequency instead would take 10 Hz, drop 12 Hz and keep 14 Hz.
    [Test]
    public void Find_Separation_CheckedAgainstTakenPeaksLargestFirst()
    {
        var amplitudes = new double[20];
        amplitudes[10] = 3.0;
        amplitudes[12] = 5.0;
        amplitudes[14] = 4.0;

        var peaks = PeakFinder.Find(OneHertzSpectrum(amplitudes), signalDuration: 1.0);

        Assert.That(peaks, Is.EqualTo(new[] { new SpectrumPeak(12.0, 5.0) }));
    }

    // Five real peaks with a side lobe 2 Hz above each. The side lobe of the largest (7.5) is larger than the
    // 4th real peak (7), so cutting to 4 before dropping would keep it and lose the 4th real peak.
    [Test]
    public void Find_CutToFourAfterDropping_KeepsTheFourLargestRealPeaks()
    {
        var amplitudes = new double[60];
        amplitudes[10] = 10.0;
        amplitudes[12] = 7.5;
        amplitudes[20] = 9.0;
        amplitudes[22] = 4.5;
        amplitudes[30] = 8.0;
        amplitudes[32] = 4.0;
        amplitudes[40] = 7.0;
        amplitudes[42] = 3.5;
        amplitudes[50] = 6.0;
        amplitudes[52] = 3.0;

        var peaks = PeakFinder.Find(OneHertzSpectrum(amplitudes), signalDuration: 1.0);

        Assert.That(peaks, Is.EqualTo(new[]
        {
            new SpectrumPeak(10.0, 10.0),
            new SpectrumPeak(20.0, 9.0),
            new SpectrumPeak(30.0, 8.0),
            new SpectrumPeak(40.0, 7.0),
        }));
    }

    [TestCase(0.0)]
    [TestCase(20.001)]
    [TestCase(double.NaN)]
    public void Find_InvalidSignalDuration_ThrowsArgumentException(double signalDuration)
    {
        var spectrum = OneHertzSpectrum(0.0, 0.0, 5.0, 0.0, 0.0);

        Assert.That(
            () => PeakFinder.Find(spectrum, signalDuration),
            Throws.InstanceOf<ArgumentException>());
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
