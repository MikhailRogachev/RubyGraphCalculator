using RubyGraphCalculator.Core.Signals;

namespace RubyGraphCalculator.Core.Contracts;

/// <summary>Generates the sum of sine waves and computes its amplitude spectrum.</summary>
public interface ISignalAnalysisService
{
    /// <summary>
    /// Generates the sum of <paramref name="components"/> and computes its amplitude spectrum.
    /// </summary>
    /// <param name="components">1 to 4 components.</param>
    /// <param name="sampleRate">Sample rate in Hz, from 1 000 to 192 000.</param>
    /// <param name="duration">Duration in seconds, from 0.1 to 20.</param>
    /// <param name="cancellationToken">Cancels the calculation.</param>
    /// <returns>The signal and its spectrum.</returns>
    /// <exception cref="ArgumentException">An argument is invalid (thrown by the awaited task).</exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="cancellationToken"/> was cancelled (thrown by the awaited task).
    /// </exception>
    Task<SignalAnalysis> AnalyzeAsync(
        IReadOnlyList<SineComponent> components,
        int sampleRate,
        double duration,
        CancellationToken cancellationToken);
}
