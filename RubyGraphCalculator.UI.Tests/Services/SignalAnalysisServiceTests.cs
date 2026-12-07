using RubyGraphCalculator.Core.Angles;
using RubyGraphCalculator.Core.Signals;
using RubyGraphCalculator.Core.Spectrum;
using RubyGraphCalculator.UI.Services;

namespace RubyGraphCalculator.UI.Tests.Services;

// The service uses the real Core: no mocks.
[TestFixture]
public sealed class SignalAnalysisServiceTests
{
    private const int ValidSampleRate = 10000;
    private const double ValidDuration = 0.1;

    private static SineComponent Valid() => new(440.0, 1.0, Angle.FromDegrees(0.0));

    private static CancellationToken CancelledToken() => new(canceled: true);

    // ===== Result =====

    // components, sampleRate, duration. 30 000 Hz at 10 000 Hz is above Nyquist (aliasing is allowed).
    private static readonly object[] ResultCases =
    [
        new object[] { new[] { new SineComponent(440.0, 1.0, Angle.FromDegrees(0.0)) }, 10000, 0.1 },
        new object[]
        {
            new[]
            {
                new SineComponent(440.0, 1.0, Angle.FromDegrees(0.0)),
                new SineComponent(1234.5, 0.5, Angle.FromDegrees(45.0)),
                new SineComponent(30000.0, 2.0, Angle.FromDegrees(300.0)),
                new SineComponent(40.0, 5.0, Angle.FromDegrees(90.0)),
            },
            10000,
            0.5,
        },
        new object[] { new[] { new SineComponent(1000.0, 2.5, Angle.FromDegrees(270.0)) }, 44100, 0.25 },
    ];

    [TestCaseSource(nameof(ResultCases))]
    public async Task AnalyzeAsync_ResultEqualsSumAndFftCalledDirectly(
        SineComponent[] components, int sampleRate, double duration)
    {
        var service = new SignalAnalysisService();
        var expectedSignal = SignalGenerator.Sum(components, sampleRate, duration);
        var expectedSpectrum = Fft.Compute(expectedSignal.Values, sampleRate);

        var analysis = await service.AnalyzeAsync(components, sampleRate, duration, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(analysis.Signal.Time, Is.EqualTo(expectedSignal.Time));
            Assert.That(analysis.Signal.Values, Is.EqualTo(expectedSignal.Values));
            Assert.That(analysis.Spectrum.Frequencies, Is.EqualTo(expectedSpectrum.Frequencies));
            Assert.That(analysis.Spectrum.Amplitudes, Is.EqualTo(expectedSpectrum.Amplitudes));
            Assert.That(analysis.Spectrum.NyquistFrequency, Is.EqualTo(expectedSpectrum.NyquistFrequency));
        });
    }

    // ===== Cancellation =====

    // Task.Run with a cancelled token gives TaskCanceledException, which derives from OperationCanceledException.
    [Test]
    public async Task AnalyzeAsync_CancelledToken_TaskFailsWithOperationCanceledException()
    {
        var service = new SignalAnalysisService();

        var task = service.AnalyzeAsync([Valid()], ValidSampleRate, ValidDuration, CancelledToken());

        await Assert.ThatAsync(() => task, Throws.InstanceOf<OperationCanceledException>());
    }

    // ===== Invalid input =====

    // The error comes from the awaited task, not from the call itself.
    private static readonly TestCaseData[] InvalidInputCases =
    [
        new TestCaseData(Array.Empty<SineComponent>(), ValidSampleRate, ValidDuration).SetName("AnalyzeAsync_NoComponents_ThrowsArgumentException"),
        new TestCaseData(new[] { Valid(), Valid(), Valid(), Valid(), Valid() }, ValidSampleRate, ValidDuration)
            .SetName("AnalyzeAsync_FiveComponents_ThrowsArgumentException"),
        new TestCaseData(new[] { Valid() }, 999, ValidDuration).SetName("AnalyzeAsync_InvalidSampleRate_ThrowsArgumentException"),
        new TestCaseData(new[] { Valid() }, ValidSampleRate, 0.0).SetName("AnalyzeAsync_InvalidDuration_ThrowsArgumentException"),
    ];

    [TestCaseSource(nameof(InvalidInputCases))]
    public async Task AnalyzeAsync_InvalidInput_TaskFailsWithArgumentException(
        SineComponent[] components, int sampleRate, double duration)
    {
        var service = new SignalAnalysisService();

        var task = service.AnalyzeAsync(components, sampleRate, duration, CancellationToken.None);

        await Assert.ThatAsync(() => task, Throws.InstanceOf<ArgumentException>());
    }

    // The token is cancelled during the work, not before it: 4 components × 3 840 000 samples and their FFT
    // take seconds. A correct implementation stops within milliseconds; an implementation that checks the
    // token only at the start finishes the whole calculation and the test fails.
    [Test]
    public async Task AnalyzeAsync_CancelledDuringWork_TaskFailsWithOperationCanceledException()
    {
        var service = new SignalAnalysisService();
        SineComponent[] components =
        [
            new(440.0, 1.0, Angle.FromDegrees(0.0)),
            new(1234.5, 0.5, Angle.FromDegrees(45.0)),
            new(15000.0, 2.0, Angle.FromDegrees(90.0)),
            new(30000.0, 5.0, Angle.FromDegrees(300.0)),
        ];
        using var source = new CancellationTokenSource();

        source.CancelAfter(TimeSpan.FromMilliseconds(50));
        var task = service.AnalyzeAsync(components, 192000, 20.0, source.Token);

        await Assert.ThatAsync(() => task, Throws.InstanceOf<OperationCanceledException>());
    }
}
