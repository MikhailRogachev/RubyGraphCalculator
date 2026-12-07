using RubyGraphCalculator.Core.Contracts;
using RubyGraphCalculator.Core.Signals;
using RubyGraphCalculator.Core.Spectrum;

namespace RubyGraphCalculator.UI.Services;

/// <summary>
/// Runs <see cref="SignalGenerator.Sum"/> and then the FFT of the sum on a background thread.
/// It calculates nothing itself.
/// </summary>
public sealed class SignalAnalysisService : ISignalAnalysisService
{
    /// <inheritdoc/>
    public Task<SignalAnalysis> AnalyzeAsync(
        IReadOnlyList<SineComponent> components,
        int sampleRate,
        double duration,
        CancellationToken cancellationToken) =>
        Task.Run(
            () =>
            {
                var signal = SignalGenerator.Sum(components, sampleRate, duration, cancellationToken);
                var spectrum = Fft.Compute(signal.Values, sampleRate, cancellationToken);

                return new SignalAnalysis(signal, spectrum);
            },
            cancellationToken);
}
