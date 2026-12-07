using RubyGraphCalculator.Core.Angles;
using RubyGraphCalculator.Core.Signals;
using RubyGraphCalculator.Core.Spectrum;

namespace RubyGraphCalculator.Core.Tests.Spectrum;

[TestFixture]
public sealed class FftTests
{
    // Multiplied by the largest amplitude (or by the energy, or by the Nyquist frequency).
    private const double RelativeTolerance = 1e-9;

    // Peaks of zero-padded signals.
    private const double PaddedTolerance = 0.01;

    private const int ValidSampleRate = 10000;

    // ===== Helpers =====

    private static int NextPowerOfTwo(int length)
    {
        var size = 1;
        while (size < length)
        {
            size *= 2;
        }

        return size;
    }

    /// <summary>Reproducible pseudo-random values in [-1, 1): energy in every spectrum point.</summary>
    private static double[] RandomValues(int length)
    {
        var random = new Random(12345);
        return Enumerable.Range(0, length).Select(_ => 2.0 * random.NextDouble() - 1.0).ToArray();
    }

    private static double[] SineValues(
        double frequency, double amplitude, double phaseDegrees, int sampleRate, double duration) =>
        SignalGenerator.Sin(frequency, amplitude, Angle.FromDegrees(phaseDegrees), sampleRate, duration).Values;

    private static SineComponent Component(double frequency, double amplitude, double phaseDegrees) =>
        new(frequency, amplitude, Angle.FromDegrees(phaseDegrees));

    private static int PeakIndex(double[] amplitudes) => Array.IndexOf(amplitudes, amplitudes.Max());

    /// <summary>Index of the spectrum point closest to <paramref name="frequency"/>.</summary>
    private static int NearestIndex(double frequency, int sampleRate, int paddedLength) =>
        (int)Math.Round(frequency * paddedLength / sampleRate);

    /// <summary>
    /// Checks the whole spectrum: the given peaks, and (almost) zero in every other point.
    /// </summary>
    private static void AssertOnlyPeaks(
        AmplitudeSpectrum spectrum, int paddedLength, params (int Index, double Amplitude)[] peaks)
    {
        var expected = new double[paddedLength / 2 + 1];
        foreach (var (index, amplitude) in peaks)
        {
            expected[index] = amplitude;
        }

        Assert.That(spectrum.Amplitudes, Is.EqualTo(expected).Within(RelativeTolerance * expected.Max()));
    }

    /// <summary>
    /// Reference amplitudes from the definition of the DFT: Xₖ = Σ x[n] · e^(−2πikn/M).
    /// </summary>
    /// <remarks>
    /// The zeros added by padding contribute nothing, so the sum runs over the original values only.
    /// k · n is reduced modulo M first, so the arguments of Math.Sin and Math.Cos stay in [0, 2π).
    /// </remarks>
    private static double[] DirectDftAmplitudes(double[] values)
    {
        var length = values.Length;
        var paddedLength = NextPowerOfTwo(length);
        var amplitudes = new double[paddedLength / 2 + 1];

        for (var k = 0; k < amplitudes.Length; k++)
        {
            var real = 0.0;
            var imaginary = 0.0;

            for (var n = 0; n < length; n++)
            {
                var angle = 2.0 * Math.PI * (k * n % paddedLength) / paddedLength;
                real += values[n] * Math.Cos(angle);
                imaginary -= values[n] * Math.Sin(angle);
            }

            var factor = k == 0 || k == paddedLength / 2 ? 1.0 : 2.0;
            amplitudes[k] = factor * Math.Sqrt(real * real + imaginary * imaginary) / length;
        }

        return amplitudes;
    }

    private static void AssertMatchesDirectDft(double[] values, int sampleRate)
    {
        var expected = DirectDftAmplitudes(values);

        var spectrum = Fft.Compute(values, sampleRate);

        Assert.That(spectrum.Amplitudes, Is.EqualTo(expected).Within(RelativeTolerance * expected.Max()));
    }

    // ===== Test oracle: direct DFT =====

    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    [TestCase(5)]
    [TestCase(7)]
    [TestCase(8)]
    [TestCase(9)]
    [TestCase(16)]
    [TestCase(100)]
    [TestCase(1000)]
    [TestCase(1023)]
    [TestCase(1024)]
    [TestCase(1025)]
    [TestCase(1500)]
    [TestCase(2047)]
    [TestCase(2048)]
    public void Compute_RandomSignal_MatchesDirectDft(int length)
    {
        AssertMatchesDirectDft(RandomValues(length), ValidSampleRate);
    }

    // 440 Hz and 1234.5 Hz fall between spectrum points here: spectral leakage must match the oracle too.
    [TestCase(440.0, 1.0, 0.0, 10000, 0.1)]
    [TestCase(440.0, 2.5, 60.0, 10000, 0.1024)]
    [TestCase(1234.5, 0.1, 123.456, 8000, 0.25)]
    [TestCase(6000.0, 5.0, 30.0, 10000, 0.2)]
    public void Compute_Sine_MatchesDirectDft(
        double frequency, double amplitude, double phaseDegrees, int sampleRate, double duration)
    {
        AssertMatchesDirectDft(
            SineValues(frequency, amplitude, phaseDegrees, sampleRate, duration), sampleRate);
    }

    // Small spectra computed by hand: they also guard against a mistake in the oracle itself.

    [Test]
    public void Compute_TwoValues_MatchesHandComputedSpectrum()
    {
        // X₀ = 1 + 2 = 3, X₁ = 1 − 2 = −1 (Nyquist); both are divided by N = 2 without the factor 2.
        var spectrum = Fft.Compute([1.0, 2.0], ValidSampleRate);

        Assert.That(spectrum.Amplitudes, Is.EqualTo(new[] { 1.5, 0.5 }).Within(RelativeTolerance * 1.5));
    }

    [Test]
    public void Compute_ThreeValues_MatchesHandComputedSpectrum()
    {
        // Padded to [1, 2, 3, 0]: X₀ = 6, X₁ = −2 − 2i, X₂ = 2. Normalized by N = 3, not M = 4.
        var expected = new[] { 2.0, 4.0 * Math.Sqrt(2.0) / 3.0, 2.0 / 3.0 };

        var spectrum = Fft.Compute([1.0, 2.0, 3.0], ValidSampleRate);

        Assert.That(spectrum.Amplitudes, Is.EqualTo(expected).Within(RelativeTolerance * 2.0));
    }

    // ===== Reference peaks =====

    // N is a power of two and the frequency falls exactly on a spectrum point.
    [TestCase(1000.0, 1.0, 0.0, 8192, 0.25, 2048, 250)]
    [TestCase(440.0, 2.5, 45.0, 8192, 0.5, 4096, 220)]
    [TestCase(40.0, 0.1, 90.0, 1024, 1.0, 1024, 40)]
    [TestCase(511.0, 5.0, 300.0, 1024, 1.0, 1024, 511)]
    [TestCase(488.28125, 1.5, 30.0, 10000, 0.1024, 1024, 50)]
    [TestCase(15000.0, 3.0, 123.456, 65536, 1.0, 65536, 15000)]
    public void Compute_SineOnSpectrumPointWithoutPadding_PeakEqualsAmplitude(
        double frequency, double amplitude, double phaseDegrees, int sampleRate, double duration,
        int expectedLength, int expectedIndex)
    {
        var values = SineValues(frequency, amplitude, phaseDegrees, sampleRate, duration);
        Assert.That(values, Has.Length.EqualTo(expectedLength), "test data");

        var spectrum = Fft.Compute(values, sampleRate);

        AssertOnlyPeaks(spectrum, expectedLength, (expectedIndex, amplitude));
        Assert.That(
            spectrum.Frequencies[expectedIndex],
            Is.EqualTo(frequency).Within(RelativeTolerance * sampleRate));
    }

    // N is not a power of two. The frequency is index · sampleRate / M, exactly on a point of the padded
    // spectrum: between points leakage lowers the peak by more than 1 %.
    [TestCase(100, 1.0, 0.0, 10000, 0.1, 1000, 1024)]
    [TestCase(256, 2.5, 45.0, 1000, 1.0, 1000, 1024)]
    [TestCase(301, 0.1, 90.0, 10000, 0.2, 2000, 2048)]
    [TestCase(200, 5.0, 300.0, 44100, 0.1, 4410, 8192)]
    [TestCase(3001, 1.5, 123.456, 48000, 0.25, 12000, 16384)]
    public void Compute_SineOnSpectrumPointWithPadding_PeakIsCloseToAmplitude(
        int index, double amplitude, double phaseDegrees, int sampleRate, double duration,
        int expectedLength, int paddedLength)
    {
        var frequency = (double)index * sampleRate / paddedLength;
        var values = SineValues(frequency, amplitude, phaseDegrees, sampleRate, duration);
        Assert.That(values, Has.Length.EqualTo(expectedLength), "test data");

        var spectrum = Fft.Compute(values, sampleRate);

        Assert.Multiple(() =>
        {
            Assert.That(PeakIndex(spectrum.Amplitudes), Is.EqualTo(index));
            Assert.That(spectrum.Amplitudes[index], Is.EqualTo(amplitude).Within(PaddedTolerance * amplitude));
        });
    }

    // ===== Frequencies =====

    // length, M, sampleRate. An odd sample rate catches integer division in sampleRate / 2.
    [TestCase(2, 2, 1000)]
    [TestCase(3, 4, 10000)]
    [TestCase(1000, 1024, 10000)]
    [TestCase(1024, 1024, 10000)]
    [TestCase(1025, 2048, 10000)]
    [TestCase(4410, 8192, 44100)]
    [TestCase(1000, 1024, 44101)]
    [TestCase(65536, 65536, 192000)]
    public void Compute_Frequencies_CoverZeroToNyquistWithConstantStep(int length, int paddedLength, int sampleRate)
    {
        var nyquist = sampleRate / 2.0;
        var tolerance = RelativeTolerance * nyquist;
        var expected = Enumerable.Range(0, paddedLength / 2 + 1)
            .Select(k => (double)k * sampleRate / paddedLength)
            .ToArray();

        var spectrum = Fft.Compute(RandomValues(length), sampleRate);

        Assert.Multiple(() =>
        {
            Assert.That(spectrum.Frequencies, Has.Length.EqualTo(paddedLength / 2 + 1));
            Assert.That(spectrum.Amplitudes, Has.Length.EqualTo(paddedLength / 2 + 1));
            Assert.That(spectrum.Frequencies, Is.EqualTo(expected).Within(tolerance));
            Assert.That(spectrum.Frequencies[0], Is.EqualTo(0.0));
            Assert.That(spectrum.Frequencies[^1], Is.EqualTo(nyquist).Within(tolerance));
            Assert.That(spectrum.NyquistFrequency, Is.EqualTo(nyquist).Within(tolerance));
        });
    }

    // ===== Edge points: no factor 2 at 0 Hz and at Nyquist =====

    [TestCase(1.0, 2)]
    [TestCase(1.0, 1024)]
    [TestCase(3.75, 2048)]
    [TestCase(-2.5, 1024)]
    public void Compute_ConstantSignalWithoutPadding_PeakOnlyAtZero(double constant, int length)
    {
        var spectrum = Fft.Compute(Enumerable.Repeat(constant, length).ToArray(), ValidSampleRate);

        // An amplitude is a magnitude, so a negative constant gives a positive peak.
        AssertOnlyPeaks(spectrum, length, (0, Math.Abs(constant)));
    }

    // Padding makes the constant leak into neighbouring points, but 0 Hz itself stays exact.
    [TestCase(1.0, 3)]
    [TestCase(3.75, 1000)]
    [TestCase(-2.5, 1025)]
    public void Compute_ConstantSignalWithPadding_ZeroPointEqualsConstant(double constant, int length)
    {
        var expected = Math.Abs(constant);

        var spectrum = Fft.Compute(Enumerable.Repeat(constant, length).ToArray(), ValidSampleRate);

        Assert.That(spectrum.Amplitudes[0], Is.EqualTo(expected).Within(RelativeTolerance * expected));
    }

    [TestCase(1.0, 2)]
    [TestCase(2.5, 1024)]
    public void Compute_AlternatingSignal_PeakOnlyAtNyquist(double amplitude, int length)
    {
        var values = Enumerable.Range(0, length).Select(n => n % 2 == 0 ? amplitude : -amplitude).ToArray();

        var spectrum = Fft.Compute(values, ValidSampleRate);

        AssertOnlyPeaks(spectrum, length, (length / 2, amplitude));
    }

    // ===== Sum of sines =====

    [Test]
    public void Compute_SumOfSinesWithoutPadding_OnlyTheirPeaks()
    {
        // N = 4096, step 2 Hz: every frequency falls exactly on a point.
        var components = new[]
        {
            Component(440.0, 1.0, 0.0),
            Component(1000.0, 2.5, 45.0),
            Component(2500.0, 0.1, 90.0),
            Component(4000.0, 5.0, 300.0),
        };
        var values = SignalGenerator.Sum(components, 8192, 0.5).Values;
        Assert.That(values, Has.Length.EqualTo(4096), "test data");

        var spectrum = Fft.Compute(values, 8192);

        AssertOnlyPeaks(spectrum, 4096, (220, 1.0), (500, 2.5), (1250, 0.1), (2000, 5.0));
    }

    [Test]
    public void Compute_SumOfSinesWithPadding_EveryPeakAtItsPlace()
    {
        // N = 10 000, M = 16 384. The points are far apart, so leakage of one sine into another is negligible.
        const int paddedLength = 16384;
        var peaks = new[]
        {
            (Index: 1000, Amplitude: 1.0),
            (Index: 3000, Amplitude: 0.5),
            (Index: 6000, Amplitude: 2.0),
        };
        var components = peaks
            .Select(p => Component((double)p.Index * ValidSampleRate / paddedLength, p.Amplitude, 30.0))
            .ToArray();
        var values = SignalGenerator.Sum(components, ValidSampleRate, 1.0).Values;
        Assert.That(values, Has.Length.EqualTo(10000), "test data");

        var amplitudes = Fft.Compute(values, ValidSampleRate).Amplitudes;

        Assert.Multiple(() =>
        {
            foreach (var (index, amplitude) in peaks)
            {
                Assert.That(
                    amplitudes[index],
                    Is.EqualTo(amplitude).Within(PaddedTolerance * amplitude),
                    $"amplitude at point {index}");
                Assert.That(
                    PeakIndex(amplitudes[(index - 500)..(index + 501)]),
                    Is.EqualTo(500),
                    $"point {index} must be the largest within 500 points");
            }
        });
    }

    // ===== Aliasing =====

    // With a power-of-two M, 4000 Hz never falls exactly on a point at 10 000 Hz (k = 0.4 · M),
    // so the peak is expected at the closest point.
    [TestCase(0.1, 1024)]
    [TestCase(0.1024, 1024)]
    [TestCase(1.0, 16384)]
    public void Compute_6000HzAt10000Hz_PeakAt4000Hz(double duration, int paddedLength)
    {
        var step = (double)ValidSampleRate / paddedLength;

        var spectrum = Fft.Compute(SineValues(6000.0, 1.0, 30.0, ValidSampleRate, duration), ValidSampleRate);

        Assert.That(
            spectrum.Frequencies[PeakIndex(spectrum.Amplitudes)],
            Is.EqualTo(4000.0).Within(step / 2.0));
    }

    [Test]
    public void Compute_6000HzAt10000Hz_SameSpectrumAs4000Hz()
    {
        // sin(2π·6000·n/10000 + φ) = sin(2π·4000·n/10000 + 180° − φ) for every integer n.
        var aliased = Fft.Compute(SineValues(6000.0, 1.0, 30.0, ValidSampleRate, 0.1), ValidSampleRate);
        var direct = Fft.Compute(SineValues(4000.0, 1.0, 150.0, ValidSampleRate, 0.1), ValidSampleRate);

        Assert.That(
            aliased.Amplitudes,
            Is.EqualTo(direct.Amplitudes).Within(RelativeTolerance * direct.Amplitudes.Max()));
    }

    [Test]
    public void Compute_AliasedSineOnSpectrumPoint_PeakEqualsAmplitude()
    {
        // 600 Hz at 1024 Hz is seen as 1024 − 600 = 424 Hz; step 1 Hz, no padding.
        var spectrum = Fft.Compute(SineValues(600.0, 2.5, 30.0, 1024, 1.0), 1024);

        AssertOnlyPeaks(spectrum, 1024, (424, 2.5));
    }

    // ===== Parseval's theorem =====

    [TestCase(2)]
    [TestCase(3)]
    [TestCase(1000)]
    [TestCase(1024)]
    [TestCase(1025)]
    [TestCase(65536)]
    [TestCase(100000)]
    public void Compute_RandomSignal_SatisfiesParsevalTheorem(int length)
    {
        AssertParseval(RandomValues(length), ValidSampleRate);
    }

    [TestCase(440.0, 10000, 0.1)]
    [TestCase(1000.0, 8192, 0.25)]
    [TestCase(6000.0, 10000, 0.5)]
    public void Compute_Sine_SatisfiesParsevalTheorem(double frequency, int sampleRate, double duration)
    {
        AssertParseval(SineValues(frequency, 2.5, 30.0, sampleRate, duration), sampleRate);
    }

    /// <summary>
    /// Checks Σx[n]² = (1/M) · Σ|Xₖ|² over all M points.
    /// </summary>
    private static void AssertParseval(double[] values, int sampleRate)
    {
        var length = values.Length;
        var paddedLength = NextPowerOfTwo(length);
        var signalEnergy = values.Sum(x => x * x);

        var amplitudes = Fft.Compute(values, sampleRate).Amplitudes;
        Assert.That(amplitudes, Has.Length.EqualTo(paddedLength / 2 + 1));

        var spectrumEnergy = 0.0;
        for (var k = 0; k < amplitudes.Length; k++)
        {
            var isEdge = k == 0 || k == paddedLength / 2;

            // Undo the normalization: |Xₖ|/N at 0 Hz and Nyquist, 2·|Xₖ|/N inside.
            var magnitude = isEdge ? amplitudes[k] * length : amplitudes[k] * length / 2.0;

            // An inner point k stands for two of the M points: k and its mirror M − k.
            spectrumEnergy += (isEdge ? 1.0 : 2.0) * magnitude * magnitude;
        }

        Assert.That(
            spectrumEnergy / paddedLength,
            Is.EqualTo(signalEnergy).Within(RelativeTolerance * signalEnergy));
    }

    // ===== Long signal: 3 840 000 samples, M = 4 194 304 =====

    // 15 000 Hz is point 327 680 exactly. 375 · 21 845 / 8192 ≈ 999.98 Hz is point 21 845 exactly,
    // but the signal does not hold a whole number of its periods.
    [TestCase(15000.0, 327_680)]
    [TestCase(375.0 * 21_845 / 8192, 21_845)]
    public void Compute_LongSignalOnSpectrumPoint_PeakInPlaceAndCloseToAmplitude(double frequency, int expectedIndex)
    {
        const int sampleRate = 192000;
        const double amplitude = 2.5;
        var values = SineValues(frequency, amplitude, 30.0, sampleRate, 20.0);
        Assert.That(values, Has.Length.EqualTo(3_840_000), "test data");

        var spectrum = Fft.Compute(values, sampleRate);

        Assert.Multiple(() =>
        {
            Assert.That(spectrum.Amplitudes, Has.Length.EqualTo(4_194_304 / 2 + 1));
            Assert.That(PeakIndex(spectrum.Amplitudes), Is.EqualTo(expectedIndex));
            Assert.That(
                spectrum.Amplitudes[expectedIndex],
                Is.EqualTo(amplitude).Within(PaddedTolerance * amplitude));
            Assert.That(
                spectrum.Frequencies[expectedIndex],
                Is.EqualTo(frequency).Within(RelativeTolerance * sampleRate));
        });
    }

    [Test]
    public void Compute_LongSignalBetweenSpectrumPoints_PeakAtNearestPoint()
    {
        const int sampleRate = 192000;
        const double frequency = 440.0;
        var values = SineValues(frequency, 1.0, 30.0, sampleRate, 20.0);

        var spectrum = Fft.Compute(values, sampleRate);

        Assert.That(
            PeakIndex(spectrum.Amplitudes),
            Is.EqualTo(NearestIndex(frequency, sampleRate, 4_194_304)));
    }

    // ===== Input is not modified =====

    // The algorithm works in place, so it must work on a copy, also when no padding is needed.
    [TestCase(1000)]
    [TestCase(1024)]
    public void Compute_DoesNotModifyInput(int length)
    {
        var values = RandomValues(length);
        var copy = values.ToArray();

        Fft.Compute(values, ValidSampleRate);

        Assert.That(values, Is.EqualTo(copy));
    }

    // ===== Boundary values are valid =====

    [TestCase(1000)]
    [TestCase(192000)]
    public void Compute_SampleRateAtBoundary_IsValid(int sampleRate)
    {
        var spectrum = Fft.Compute([1.0, 2.0], sampleRate);

        Assert.That(
            spectrum.NyquistFrequency,
            Is.EqualTo(sampleRate / 2.0).Within(RelativeTolerance * sampleRate));
    }

    // ===== Invalid input =====

    [Test]
    public void Compute_NullValues_ThrowsArgumentException()
    {
        Assert.That(() => Fft.Compute(null!, ValidSampleRate), Throws.InstanceOf<ArgumentException>());
    }

    [TestCase(0)]
    [TestCase(1)]
    public void Compute_FewerThanTwoValues_ThrowsArgumentException(int length)
    {
        Assert.That(
            () => Fft.Compute(RandomValues(length), ValidSampleRate),
            Throws.InstanceOf<ArgumentException>());
    }

    // First, middle and last position; with padding (15 values) and without (16 values).
    [Test]
    public void Compute_NonFiniteValue_ThrowsArgumentException(
        [Values(double.NaN, double.PositiveInfinity, double.NegativeInfinity)] double invalid,
        [Values(15, 16)] int length,
        [Values(0, 1, 2)] int positionInHalves)
    {
        var values = RandomValues(length);
        values[positionInHalves * (length - 1) / 2] = invalid;

        Assert.That(() => Fft.Compute(values, ValidSampleRate), Throws.InstanceOf<ArgumentException>());
    }

    [TestCase(999)]
    [TestCase(192001)]
    [TestCase(0)]
    [TestCase(-10000)]
    public void Compute_InvalidSampleRate_ThrowsArgumentException(int sampleRate)
    {
        Assert.That(() => Fft.Compute([1.0, 2.0], sampleRate), Throws.InstanceOf<ArgumentException>());
    }

    // ===== Cancellation =====

    private static CancellationToken CancelledToken() => new(canceled: true);

    [TestCase(15)]
    [TestCase(16)]
    public void Compute_CancelledToken_ThrowsOperationCanceledException(int length)
    {
        Assert.That(
            () => Fft.Compute(RandomValues(length), ValidSampleRate, CancelledToken()),
            Throws.InstanceOf<OperationCanceledException>());
    }

    // Arguments are validated before the token is checked.
    private static readonly TestCaseData[] InvalidComputeArguments =
    [
        new TestCaseData(null, ValidSampleRate).SetName("Compute_NullValues_CancelledToken"),
        new TestCaseData(new[] { 1.0 }, ValidSampleRate).SetName("Compute_OneValue_CancelledToken"),
        new TestCaseData(new[] { 1.0, double.NaN }, ValidSampleRate).SetName("Compute_NaN_CancelledToken"),
        new TestCaseData(new[] { 1.0, 2.0 }, 999).SetName("Compute_InvalidSampleRate_CancelledToken"),
    ];

    [TestCaseSource(nameof(InvalidComputeArguments))]
    public void Compute_InvalidArgumentsWithCancelledToken_ThrowsArgumentException(double[]? values, int sampleRate)
    {
        Assert.That(
            () => Fft.Compute(values!, sampleRate, CancelledToken()),
            Throws.InstanceOf<ArgumentException>());
    }

    // With and without padding; both run through all butterfly stages.
    [TestCase(1000)]
    [TestCase(1024)]
    public void Compute_TokenNotCancelled_GivesExactlyTheSameArraysAsWithoutToken(int length)
    {
        var values = RandomValues(length);
        using var source = new CancellationTokenSource();

        var withoutToken = Fft.Compute(values, ValidSampleRate);
        var withToken = Fft.Compute(values, ValidSampleRate, source.Token);

        Assert.Multiple(() =>
        {
            Assert.That(withToken.Frequencies, Is.EqualTo(withoutToken.Frequencies));
            Assert.That(withToken.Amplitudes, Is.EqualTo(withoutToken.Amplitudes));
            Assert.That(withToken.NyquistFrequency, Is.EqualTo(withoutToken.NyquistFrequency));
        });
    }

    // The token is cancelled during the work, not before it: a transform of 4 194 304 points takes far longer
    // than 50 ms. A correct implementation stops within milliseconds; an implementation that checks the token
    // only at the start finishes the whole calculation and the test fails.
    [Test]
    public void Compute_CancelledDuringWork_ThrowsOperationCanceledException()
    {
        var values = RandomValues(4194304);
        using var source = new CancellationTokenSource();

        source.CancelAfter(TimeSpan.FromMilliseconds(50));

        Assert.That(
            () => Fft.Compute(values, ValidSampleRate, source.Token),
            Throws.InstanceOf<OperationCanceledException>());
    }
}
