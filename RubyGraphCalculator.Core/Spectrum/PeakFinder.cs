namespace RubyGraphCalculator.Core.Spectrum;

/// <summary>Finds the largest peaks of an amplitude spectrum for the chart labels.</summary>
public static class PeakFinder
{
    private const int MaxPeaks = 4;

    // Only peaks strictly above this share of the largest amplitude get a label.
    private const double ThresholdRatio = 0.1;

    /// <summary>
    /// Returns at most 4 peaks strictly above 10 % of the largest amplitude, largest first;
    /// equal amplitudes by frequency, lowest first.
    /// </summary>
    /// <remarks>
    /// A point is a peak when it is strictly greater than its left neighbour and not less than its right one,
    /// so on a flat top only the leftmost point is a peak. A missing neighbour counts as lower: the first point
    /// is a peak when it is not less than its right neighbour, the last one when it is strictly greater than
    /// its left one.
    /// </remarks>
    /// <param name="spectrum">The spectrum to search.</param>
    /// <exception cref="ArgumentNullException"><paramref name="spectrum"/> is null.</exception>
    public static IReadOnlyList<SpectrumPeak> Find(AmplitudeSpectrum spectrum)
    {
        ArgumentNullException.ThrowIfNull(spectrum);

        var amplitudes = spectrum.Amplitudes;
        if (amplitudes.Length == 0)
        {
            return [];
        }

        // A spectrum of zeros has a threshold of 0 and no point strictly above it, so no peaks.
        var threshold = amplitudes.Max() * ThresholdRatio;
        var peaks = new List<SpectrumPeak>();

        for (var k = 0; k < amplitudes.Length; k++)
        {
            var amplitude = amplitudes[k];
            var aboveLeft = k == 0 || amplitude > amplitudes[k - 1];
            var notBelowRight = k == amplitudes.Length - 1 || amplitude >= amplitudes[k + 1];

            if (aboveLeft && notBelowRight && amplitude > threshold)
            {
                peaks.Add(new SpectrumPeak(spectrum.Frequencies[k], amplitude));
            }
        }

        return peaks
            .OrderByDescending(peak => peak.Amplitude)
            .ThenBy(peak => peak.Frequency)
            .Take(MaxPeaks)
            .ToArray();
    }
}
