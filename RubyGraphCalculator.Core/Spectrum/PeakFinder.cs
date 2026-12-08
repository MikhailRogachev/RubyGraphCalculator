using RubyGraphCalculator.Core.Contracts;

namespace RubyGraphCalculator.Core.Spectrum;

/// <summary>Finds the largest peaks of an amplitude spectrum for the chart labels.</summary>
public static class PeakFinder
{
    private const int MaxPeaks = 4;

    // Only peaks strictly above this share of the largest amplitude get a label.
    private const double ThresholdRatio = 0.1;

    // Side lobes of a zero-padded sine lie within about 3 / duration Hz of its main peak.
    private const double SideLobePeriods = 3.0;

    /// <summary>
    /// Returns at most 4 peaks strictly above 10 % of the largest amplitude, largest first;
    /// equal amplitudes by frequency, lowest first.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A point is a peak when it is strictly greater than its left neighbour and not less than its right one,
    /// so on a flat top only the leftmost point is a peak. A missing neighbour counts as lower: the first point
    /// is a peak when it is not less than its right neighbour, the last one when it is strictly greater than
    /// its left one.
    /// </para>
    /// <para>
    /// Side lobes: zero-padding turns one sine into a main peak with side lobes (about 22 %, 13 %, 9 % of it)
    /// within about 3 / duration Hz. With <paramref name="signalDuration"/> set, peaks are taken largest first,
    /// and a peak closer than 3 / signalDuration Hz to an already taken peak is dropped, before the cut to 4.
    /// </para>
    /// </remarks>
    /// <param name="spectrum">The spectrum to search.</param>
    /// <param name="signalDuration">
    /// Duration of the signal in seconds, from 0.1 to 20; null (hand-made spectra) turns the side lobe rule off.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="spectrum"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="signalDuration"/> is outside its range, NaN or infinity.</exception>
    public static IReadOnlyList<SpectrumPeak> Find(AmplitudeSpectrum spectrum, double? signalDuration = null)
    {
        ArgumentNullException.ThrowIfNull(spectrum);

        if (signalDuration is { } duration)
        {
            LimitCheckGuard.ThrowIfOutOfRange(SignalValidator.CheckDuration(duration), nameof(signalDuration));
        }

        // Without a duration no two peaks are too close.
        var separation = signalDuration is { } d ? SideLobePeriods / d : 0.0;

        var candidates = FindLocalPeaks(spectrum)
            .OrderByDescending(peak => peak.Amplitude)
            .ThenBy(peak => peak.Frequency);

        // Largest first: a peak is checked only against the peaks already taken, never against dropped ones.
        var taken = new List<SpectrumPeak>(MaxPeaks);

        foreach (var candidate in candidates)
        {
            if (taken.All(peak => Math.Abs(candidate.Frequency - peak.Frequency) >= separation))
            {
                taken.Add(candidate);

                if (taken.Count == MaxPeaks)
                {
                    break;
                }
            }
        }

        return taken;
    }

    /// <summary>All points that are peaks by the neighbour rule and strictly above the threshold.</summary>
    private static List<SpectrumPeak> FindLocalPeaks(AmplitudeSpectrum spectrum)
    {
        var amplitudes = spectrum.Amplitudes;
        var peaks = new List<SpectrumPeak>();

        if (amplitudes.Length == 0)
        {
            return peaks;
        }

        // A spectrum of zeros has a threshold of 0 and no point strictly above it, so no peaks.
        var threshold = amplitudes.Max() * ThresholdRatio;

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

        return peaks;
    }
}
