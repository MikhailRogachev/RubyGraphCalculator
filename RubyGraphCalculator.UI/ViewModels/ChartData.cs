namespace RubyGraphCalculator.UI.ViewModels;

/// <summary>
/// Data of both charts from one calculation: the sum of the signals on top, its spectrum below.
/// </summary>
/// <param name="SumValues">Values of the sum, one per sample.</param>
/// <param name="SampleRate">Sample rate in Hz: the sample spacing of <paramref name="SumValues"/> is 1 / SampleRate.</param>
/// <param name="SumLimit">The sum of the amplitudes: the top chart's Y axis is fixed at ±SumLimit.</param>
/// <param name="SpectrumFrequencies">Frequencies of the spectrum points in Hz.</param>
/// <param name="SpectrumAmplitudes">Amplitudes; one value per element of <paramref name="SpectrumFrequencies"/>.</param>
/// <param name="InitialSpan">The time span in seconds the top chart shows first (from <c>SignalView.InitialSpan</c>).</param>
/// <param name="Peaks">Labels of the spectrum peaks, in the order <c>PeakFinder.Find</c> returns them.</param>
/// <remarks>
/// Record equality compares the arrays and the list by reference, not by content.
/// </remarks>
public sealed record ChartData(
    double[] SumValues,
    double SampleRate,
    double SumLimit,
    double[] SpectrumFrequencies,
    double[] SpectrumAmplitudes,
    double InitialSpan,
    IReadOnlyList<PeakLabel> Peaks);
