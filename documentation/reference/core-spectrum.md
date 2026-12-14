# `RubyGraphCalculator.Core.Spectrum`

`RubyGraphCalculator.Core/Spectrum/` — FFT and amplitude spectrum, peak search, Nyquist and
aliasing checks.

## `AmplitudeSpectrum` (sealed record)

`record AmplitudeSpectrum(double[] Frequencies, double[] Amplitudes, double NyquistFrequency)` —
`Amplitudes[k]` at `Frequencies[k]` (Hz), from 0 Hz to `NyquistFrequency` (sample rate / 2)
inclusive. File: `Spectrum/AmplitudeSpectrum.cs`.
**Throws:** `ArgumentNullException` for a null array; `ArgumentException` when the lengths differ.

## `Fft` (static class)

File: `Spectrum/Fft.cs`.

### `Compute(double[] values, int sampleRate, CancellationToken cancellationToken = default)`

Computes the amplitude spectrum of real `values` sampled at `sampleRate`. Takes only the values:
the sample rate gives the frequencies.

| Parameter | Type | Unit / range | Description |
|---|---|---|---|
| `values` | `double[]` | at least 2 finite values | The signal |
| `sampleRate` | `int` | Hz, 1 000–192 000 | Sample rate of `values` |
| `cancellationToken` | `CancellationToken` | — | Checked every 4096 twiddle factors and before each butterfly stage |

**Returns:** `AmplitudeSpectrum`
**Throws:** `ArgumentNullException` when `values` is null; `ArgumentException` for fewer than 2
values or a NaN/infinity value; `ArgumentOutOfRangeException` for a sample rate out of range;
`OperationCanceledException` when the token is cancelled.

How it works:

1. A signal of length N that is not a power of two is zero-padded to the next power of two M.
2. Iterative in-place radix-2 Cooley–Tukey with bit-reversal permutation. Complex numbers are two
   `double` arrays; twiddle factors e^(−2πik/M) come from `Trig.Sin`/`Trig.Cos`.
3. The spectrum has M/2 + 1 points at k · sampleRate / M Hz for k = 0 … M/2.
4. Normalization uses the original length N: amplitude = 2·|Xₖ| / N for 0 < k < M/2, and
   |Xₖ| / N at 0 Hz and at Nyquist.

Example: 96 000 samples at 24 000 Hz → M = 131 072, spectrum step 24 000 / 131 072 ≈ 0.183 Hz.

A sine of amplitude A gives a peak of exactly A only when its frequency falls on a spectrum point
of an unpadded signal. Otherwise the peak is lower — about A · sinc(d · duration), where d is the
distance to the nearest spectrum point (up to about 15 % lower) — and energy leaks into
neighbouring points (spectral leakage). This is expected, not a bug.

## `SpectrumPeak` (sealed record)

`record SpectrumPeak(double Frequency, double Amplitude)` — one peak. File: `Spectrum/SpectrumPeak.cs`.

## `PeakFinder` (static class)

File: `Spectrum/PeakFinder.cs`.

### `Find(AmplitudeSpectrum spectrum, double? signalDuration = null)`

| Parameter | Type | Unit / range | Description |
|---|---|---|---|
| `spectrum` | `AmplitudeSpectrum` | — | Spectrum to search |
| `signalDuration` | `double?` | s, 0.1–20 or null | Enables the side-lobe rule |

**Returns:** `IReadOnlyList<SpectrumPeak>`, at most 4, ordered by amplitude (largest first),
equal amplitudes by frequency (lowest first).
**Throws:** `ArgumentNullException` when `spectrum` is null; `ArgumentOutOfRangeException` for an
invalid duration.

Rules:

- A point is a peak when it is strictly greater than its left neighbour and not less than its right
  one (on a flat top only the leftmost point). A missing neighbour counts as lower.
- Only peaks strictly above 10 % of the largest amplitude. A spectrum of zeros has no peaks.
- With `signalDuration`, peaks are taken largest first and a peak closer than 3 / duration Hz to
  an already taken one is dropped (side lobes of zero-padding).

## `Aliasing` (static class)

File: `Spectrum/Aliasing.cs`. Every method validates `frequency` (40–30 000 Hz) and `sampleRate`
(1 000–192 000 Hz) and throws `ArgumentOutOfRangeException` when out of range.

| Method | Returns |
|---|---|
| `IsAtNyquist(double frequency, int sampleRate)` | `true` only when frequency == sampleRate / 2 exactly |
| `IsAboveNyquist(double frequency, int sampleRate)` | `true` only when frequency > sampleRate / 2 |
| `ApparentFrequency(double frequency, int sampleRate)` | Where the frequency appears in the spectrum: r = frequency mod sampleRate; r if r ≤ sampleRate / 2, otherwise sampleRate − r |

```csharp
Aliasing.ApparentFrequency(6000, 10000);    // 4000
Aliasing.ApparentFrequency(12000, 10000);   // 2000
Aliasing.ApparentFrequency(25000, 10000);   // 5000
```

At exactly Nyquist the samples are A · sin(πn + phase): at 0° all are 0, at 90° they alternate ±A.

## Related

- [Architecture: Spectrum](../architecture.md#spectrum-rubygraphcalculatorcorespectrum)
- Tests: `RubyGraphCalculator.Core.Tests/Spectrum/FftTests.cs`, `PeakFinderTests.cs`, `AliasingTests.cs`, `AmplitudeSpectrumTests.cs`
