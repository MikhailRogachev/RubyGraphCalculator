using RubyGraphCalculator.Core.Signals;
using RubyGraphCalculator.Core.Spectrum;

namespace RubyGraphCalculator.Core.Contracts;

/// <summary>The result of one analysis: the sum of the sine waves and its amplitude spectrum.</summary>
/// <param name="Signal">The generated sum of the components.</param>
/// <param name="Spectrum">The amplitude spectrum of <paramref name="Signal"/>.</param>
public sealed record SignalAnalysis(Signal Signal, AmplitudeSpectrum Spectrum);
