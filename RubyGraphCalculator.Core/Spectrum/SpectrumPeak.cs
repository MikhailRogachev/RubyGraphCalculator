namespace RubyGraphCalculator.Core.Spectrum;

/// <summary>A peak of an amplitude spectrum.</summary>
/// <param name="Frequency">Frequency of the peak point in Hz.</param>
/// <param name="Amplitude">Amplitude of the peak point.</param>
public sealed record SpectrumPeak(double Frequency, double Amplitude);
