namespace RubyGraphCalculator.Core.Spectrum;

/// <summary>
/// A one-sided amplitude spectrum: <see cref="Amplitudes"/>[k] is the amplitude at
/// <see cref="Frequencies"/>[k] (Hz), from 0 Hz to <see cref="NyquistFrequency"/> inclusive.
/// </summary>
/// <param name="NyquistFrequency">Half of the sample rate, in Hz.</param>
/// <remarks>
/// Record equality compares the arrays by reference, not by content.
/// </remarks>
public sealed record AmplitudeSpectrum(double[] Frequencies, double[] Amplitudes, double NyquistFrequency)
{
    /// <summary>Frequencies of the spectrum points in Hz.</summary>
    public double[] Frequencies { get; } = Frequencies ?? throw new ArgumentNullException(nameof(Frequencies));

    /// <summary>Amplitudes; one value per element of <see cref="Frequencies"/>.</summary>
    public double[] Amplitudes { get; } = ValidateAmplitudes(Frequencies, Amplitudes);

    private static double[] ValidateAmplitudes(double[]? frequencies, double[] amplitudes)
    {
        ArgumentNullException.ThrowIfNull(amplitudes, nameof(Amplitudes));

        if (frequencies is not null && frequencies.Length != amplitudes.Length)
        {
            throw new ArgumentException(
                $"Frequencies and Amplitudes must have the same length, but were {frequencies.Length} and {amplitudes.Length}.",
                nameof(Amplitudes));
        }

        return amplitudes;
    }
}
