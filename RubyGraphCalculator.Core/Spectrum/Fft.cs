using System.Numerics;
using RubyGraphCalculator.Core.Angles;
using RubyGraphCalculator.Core.Contracts;
using RubyGraphCalculator.Core.Trigonometry;

namespace RubyGraphCalculator.Core.Spectrum;

/// <summary>Computes the amplitude spectrum of a sampled signal.</summary>
public static class Fft
{
    private const int MinLength = 2;

    // Checking the token on every factor would slow the loop down; 4096 factors take well under a millisecond.
    private const int CancellationCheckInterval = 4096;

    /// <summary>
    /// Computes the one-sided amplitude spectrum of <paramref name="values"/>. A signal of length N that is
    /// not a power of two is zero-padded to the next power of two M; the spectrum has M / 2 + 1 points.
    /// </summary>
    /// <param name="values">Signal values; at least 2, all finite. The array is not modified.</param>
    /// <param name="sampleRate">Sample rate in Hz, from 1 000 to 192 000.</param>
    /// <param name="cancellationToken">Cancels the transform. Arguments are validated first.</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="values"/> is null, has fewer than 2 elements, or contains NaN or infinity,
    /// or <paramref name="sampleRate"/> is outside its range.
    /// </exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public static AmplitudeSpectrum Compute(
        double[] values, int sampleRate, CancellationToken cancellationToken = default)
    {
        Validate(values, sampleRate);

        var paddedLength = checked((int)BitOperations.RoundUpToPowerOf2((uint)values.Length));

        // The transform works in place, so it gets a copy; the elements past values.Length stay 0 (padding).
        var real = new double[paddedLength];
        var imaginary = new double[paddedLength];
        values.CopyTo(real, 0);

        Transform(real, imaginary, cancellationToken);

        return ToAmplitudeSpectrum(real, imaginary, values.Length, sampleRate);
    }

    private static void Validate(double[] values, int sampleRate)
    {
        ArgumentNullException.ThrowIfNull(values);

        if (values.Length < MinLength)
        {
            throw new ArgumentException(
                $"At least {MinLength} values are required, but there were {values.Length}.", nameof(values));
        }

        LimitCheckGuard.ThrowIfOutOfRange(SignalValidator.CheckSampleRate(sampleRate), nameof(sampleRate));

        for (var n = 0; n < values.Length; n++)
        {
            if (!double.IsFinite(values[n]))
            {
                throw new ArgumentException(
                    $"Values must be finite numbers, but value {n} was {values[n]}.", nameof(values));
            }
        }
    }

    /// <summary>
    /// Iterative in-place radix-2 Cooley–Tukey transform. The array length must be a power of two.
    /// The token is checked every 4096 twiddle factors and before each butterfly stage.
    /// </summary>
    private static void Transform(double[] real, double[] imaginary, CancellationToken cancellationToken)
    {
        var length = real.Length;
        var (twiddleReal, twiddleImaginary) = CreateTwiddleFactors(length, cancellationToken);

        PermuteBitReversed(real, imaginary);

        // Each stage merges pairs of transforms of size half into transforms of size 2 · half.
        for (var half = 1; half < length; half *= 2)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // e^(−2πij/(2·half)) = e^(−2πi·(j·stride)/length): one table serves all stages.
            var stride = length / (2 * half);

            for (var start = 0; start < length; start += 2 * half)
            {
                for (var j = 0; j < half; j++)
                {
                    var top = start + j;
                    var bottom = top + half;
                    var wReal = twiddleReal[j * stride];
                    var wImaginary = twiddleImaginary[j * stride];

                    var productReal = wReal * real[bottom] - wImaginary * imaginary[bottom];
                    var productImaginary = wReal * imaginary[bottom] + wImaginary * real[bottom];

                    real[bottom] = real[top] - productReal;
                    imaginary[bottom] = imaginary[top] - productImaginary;
                    real[top] += productReal;
                    imaginary[top] += productImaginary;
                }
            }
        }
    }

    /// <summary>Returns e^(−2πik/length) = cos(2πk/length) − i·sin(2πk/length) for k = 0 … length/2 − 1.</summary>
    /// <remarks>
    /// Every factor is computed directly from k. Multiplying the previous factor by a constant
    /// would accumulate rounding errors over millions of points.
    /// </remarks>
    private static (double[] Real, double[] Imaginary) CreateTwiddleFactors(
        int length, CancellationToken cancellationToken)
    {
        var real = new double[length / 2];
        var imaginary = new double[length / 2];

        for (var k = 0; k < real.Length; k++)
        {
            if (k % CancellationCheckInterval == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            var angle = Angle.FromRadians(Math.Tau * k / length);

            real[k] = Trig.Cos(angle);
            imaginary[k] = -Trig.Sin(angle);
        }

        return (real, imaginary);
    }

    /// <summary>Swaps every element with the one whose index has the same bits in reverse order.</summary>
    private static void PermuteBitReversed(double[] real, double[] imaginary)
    {
        var length = real.Length;
        var reversed = 0;

        for (var index = 1; index < length; index++)
        {
            // Adds 1 to the reversed index: the carry runs from the highest bit down.
            var bit = length / 2;
            while ((reversed & bit) != 0)
            {
                reversed ^= bit;
                bit /= 2;
            }

            reversed |= bit;

            // Each pair is swapped once.
            if (index < reversed)
            {
                (real[index], real[reversed]) = (real[reversed], real[index]);
                (imaginary[index], imaginary[reversed]) = (imaginary[reversed], imaginary[index]);
            }
        }
    }

    private static AmplitudeSpectrum ToAmplitudeSpectrum(
        double[] real, double[] imaginary, int originalLength, int sampleRate)
    {
        var paddedLength = real.Length;
        var last = paddedLength / 2;
        var frequencies = new double[last + 1];
        var amplitudes = new double[last + 1];

        for (var k = 0; k <= last; k++)
        {
            // An inner point also stands for its mirror paddedLength − k; 0 Hz and Nyquist have no mirror.
            var factor = k == 0 || k == last ? 1.0 : 2.0;
            var magnitude = Math.Sqrt(real[k] * real[k] + imaginary[k] * imaginary[k]);

            frequencies[k] = (double)k * sampleRate / paddedLength;

            // Padding zeros add no energy, so the original length is used.
            amplitudes[k] = factor * magnitude / originalLength;
        }

        return new AmplitudeSpectrum(frequencies, amplitudes, sampleRate / 2.0);
    }
}
