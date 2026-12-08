# RubyGraphCalculator.Core — Mathematical Library
- Contains interfaces and classes for calculations: sin, cos, signal generation, FFT, and spectrograms
  All calculations are implemented here; `RubyGraphCalculator.UI` only invokes them
- External NuGet packages are prohibited. All algorithms must be custom-built
- No dependencies on WPF, UI, or logging
- Angles are represented by the `Angle` type (`Angle.FromDegrees`, `Angle.FromRadians`, properties `Degrees` and `Radians`).
  Internally `Angle` stores radians, because all trigonometric algorithms work in radians.
  Trigonometric functions accept `Angle`, not `double`
- `Angle` is normalized on creation to the range [0°, 360°) by removing full turns.
  Negative angles are normalized too: 450° → 90°, -90° → 270°, -450° → 270°, 720° → 0°.
  Radians are normalized the same way, to [0, 2π). The result is never equal to 360° (or 2π)
- `FromDegrees` normalizes in degrees first, then converts to radians, so whole-degree angles
  are normalized exactly (e.g. -36000° → 0°, not 359.999...°)
- `Angle.FromDegrees` and `Angle.FromRadians` throw `ArgumentException` for NaN and infinity
- `Angle.DegreesToRadians(double)` and `Angle.RadiansToDegrees(double)` are static unit conversions
  without normalization (450 → 7.853981…; -90 → -1.570796…). The UI uses them when the user switches
  the phase unit. They return NaN/infinity unchanged and never throw
- `Trig.Sin` reduces the angle from [0, 2π) to [0, π/2] using symmetry, then evaluates a Taylor series
- `Trig.Cos` is implemented via `Trig.Sin`: cos x = sin(x + π/2)
- Core never calls `Math.Sin`, `Math.Cos` or other `Math` trigonometric functions.
  Tests may use them as a reference
- All input limits live in `Contracts/SignalLimits` (public constants): frequency, amplitude,
  sample rate, duration, number of components. `SignalGenerator`, `Fft` and the UI use them;
  never copy these numbers. Tests keep their own literal values: they are an independent specification
- `Contracts/SignalValidator` checks whether numbers are allowed: frequency, amplitude, sample rate,
  duration and the number of components (using `SignalLimits`). It works with numbers only, never with text.
  It returns data about the result (which value was checked, the value, the bounds), not a ready message:
  the UI writes the texts. `SignalGenerator` and `Fft` use it instead of their own range checks
- Use `Math.Tau` for 2π; do not define own TwoPi constants
- `SignalGenerator.Sin(frequency, amplitude, phase, sampleRate, duration)` returns `Signal(Time, Values)`
- Valid ranges (outside → `ArgumentException`, also for NaN and infinity):
  frequency 40–30 000 Hz, amplitude 0.1–5, sampleRate 1 000–192 000 Hz, duration 0.1–20 s
- Number of samples: N = floor(duration × sampleRate + 1e-9). The small epsilon prevents
  losing a sample to rounding (0.7 s × 44 100 Hz = 30 869.999…, but N must be 30 870)
- Times: tₙ = n / sampleRate, starting at 0
- The phase of each sample is computed directly from n, never accumulated.
  Reduce to the fractional number of cycles first: (frequency · n mod sampleRate) / sampleRate,
  then multiply by 2π — computing 2π·f·t directly loses precision for long signals
- A sum of sine waves: `SignalGenerator.Sum(IReadOnlyList<SineComponent> components, int sampleRate, double duration)`
  returns `Signal(Time, Values)`. `SineComponent` is `record SineComponent(double Frequency, double Amplitude, Angle Phase)`
  in `Signals/`. Sample rate and duration are passed once: all components share one time grid
- `Sum` accepts 1 to 4 components; 0, more than 4 or null → `ArgumentException`.
  Each component uses the same ranges as `Sin`. Components with equal frequencies are allowed
- `Sum` is computed in one pass: for each sample n, add up all components. Never generate each component
  as a separate `Signal` and add the arrays (4 components at 20 s × 192 kHz would allocate ~250 MB).
  The phase of each component is computed as in `Sin` (fractional cycles, never accumulated)
- `Sin` is implemented via `Sum` with one component. Do not duplicate the generation logic in `Sin`
- FFT: `Fft.Compute(double[] values, int sampleRate)` in `Spectrum/` returns
  `record AmplitudeSpectrum(double[] Frequencies, double[] Amplitudes, double NyquistFrequency)`.
  Never name a type like its namespace (a type `Spectrum` in namespace `...Spectrum` forces aliases everywhere)
  It takes only the values: the time axis is not needed, the sample rate gives the frequencies
- Input: at least 2 values; sampleRate in the same range as for signals (1 000–192 000 Hz).
  Fewer than 2 values, null, NaN or infinity in the values, or sampleRate out of range → `ArgumentException`
- A signal of length N that is not a power of two is zero-padded to the next power of two M.
  The spectrum has M/2 + 1 points: frequencies k · sampleRate / M for k = 0 … M/2 (0 Hz to Nyquist inclusive)
- FFT is an iterative in-place radix-2 Cooley–Tukey with bit-reversal permutation, never recursive
  (a recursive version allocates many temporary arrays at 4 194 304 points)
- Complex numbers are kept in two arrays (real and imaginary parts). Do not use `System.Numerics.Complex`:
  its Exp/FromPolarCoordinates call Math.Sin/Math.Cos internally. Twiddle factors e^(−2πik/M) use `Trig.Sin`/`Trig.Cos`
- Normalization uses the original length N (not M): amplitude = 2·|Xₖ| / N for 0 < k < M/2,
  and |Xₖ| / N for k = 0 and k = M/2 (no factor 2 at 0 Hz and at Nyquist)
- A sine wave with amplitude A gives a peak of exactly A only when its frequency falls exactly on a spectrum point
  of an unpadded signal (N a power of two, a whole number of periods). Otherwise the peak is lower, depending on
  the distance d (Hz) from the frequency to the nearest spectrum point: about A · sinc(d · duration), where
  sinc(x) = sin(πx) / (πx). Examples: 200 Hz, 10000 Hz, 1 s → d ≈ 0.195 Hz → ≈ 0.939 A; the worst case (half a
  spectrum step from a point) is about 15 % lower. This is expected (scalloping), not a bug: never "fix" the FFT
  to bring such peaks to A. Tests that expect a peak close to A must use frequencies on spectrum points
  If the frequency falls between spectrum points, the energy leaks into neighbouring points (spectral leakage) -
  this is expected behaviour, not a bug
- Core does not throw for frequencies above Nyquist. It exposes the Nyquist frequency so the UI can warn
- `Spectrum/Aliasing` (static): `IsAtNyquist(frequency, sampleRate)` is true only when frequency == sampleRate / 2
  exactly (user input like 5000 at 10000 Hz or 22050.5 at 44101 Hz is exact in double). The samples of such a sine
  are A·sin(πn + phase): at 0° all are 0, at 90° they alternate ±A. Same validation as `IsAboveNyquist`
- `Spectrum/Aliasing` (static): `IsAboveNyquist(frequency, sampleRate)` is true only when frequency > sampleRate / 2
  (exactly at Nyquist → false). `ApparentFrequency(frequency, sampleRate)` is where the frequency appears in the
  spectrum: r = frequency mod sampleRate; r if r ≤ sampleRate / 2, otherwise sampleRate − r
  (6000 Hz at 10000 Hz → 4000 Hz; 12000 → 2000; 25000 → 5000). Both validate frequency and sampleRate with
  `SignalValidator` (out of range → `ArgumentException`)
- `Signals/SignalView.InitialSpan(IReadOnlyList<SineComponent> components, double duration)` is the time span
  the top chart shows first: 5 periods of the lowest frequency, but not more than the signal: min(5 / fmin, duration)
  (40 Hz → 0.125 s; 440 Hz → 5/440 s; 40 Hz with duration 0.1 → 0.1). Components and duration are validated
  like in `Sum` (invalid → `ArgumentException`)
- `Spectrum/PeakFinder.Find(AmplitudeSpectrum spectrum, double? signalDuration = null)` returns `IReadOnlyList<SpectrumPeak>`,
  `record SpectrumPeak(double Frequency, double Amplitude)` in `Spectrum/`. Rules:
  - a point is a peak when it is strictly greater than its left neighbour and not less than its right one
    (on a flat top of equal points only the leftmost is a peak). A missing neighbour counts as lower:
    the first point (0 Hz) is a peak when it is not less than its right neighbour, the last point (Nyquist)
    when it is strictly greater than its left one. So a flat top that starts at 0 Hz still gets one peak at 0 Hz
  - only peaks strictly above 10 % of the largest amplitude; at most 4
  - side lobes: zero-padding turns one sine into a main peak with side lobes (about 22 %, 13 %, 9 % of it)
    within about 3 / duration Hz. With `signalDuration` set, peaks are taken largest first, and a peak closer than
    3 / signalDuration Hz to an already taken peak is dropped (before the cut to 4). Without it (null) there is no
    such rule (hand-made spectra). An invalid duration → `ArgumentException` (same range as signals)
  - ordered by amplitude, largest first; equal amplitudes by frequency, lowest first
  - a spectrum of zeros has no peaks; null → `ArgumentNullException`
- Cancellation: `Sum` and `Fft.Compute` take an optional last parameter `CancellationToken cancellationToken = default`.
  Existing calls do not change. Arguments are validated first (invalid input → `ArgumentException` even if cancelled).
  `Sum` checks the token every 4096 samples (including sample 0); `Fft.Compute` every 4096 twiddle factors
  (building the table of M/2 factors with `Trig` takes as long as a large `Sum`) and before each butterfly stage;
  a cancelled token → `OperationCanceledException` via `ThrowIfCancellationRequested`. Checking every sample
  would slow the loop down; 4096 samples take well under a millisecond, so a cancel still reacts at once.
  With a token that is not cancelled the result is exactly the same as without a token. `Sin` gets no token
- `Contracts/ISignalAnalysisService`: `Task<SignalAnalysis> AnalyzeAsync(IReadOnlyList<SineComponent> components,
  int sampleRate, double duration, CancellationToken cancellationToken)` with
  `record SignalAnalysis(Signal Signal, AmplitudeSpectrum Spectrum)` in `Contracts/`. Core only declares
  the contract: the implementation is `SignalAnalysisService` in `RubyGraphCalculator.UI/Services`
- Input data errors are handled via exceptions (`ArgumentException`, etc.) `RubyGraphCalculator.UI` is responsible for logging them
- Every new feature must include tests in `RubyGraphCalculator.Core.Tests`

## Folder structure
- Folders by feature: `Angles/`, `Trigonometry/`, `Signals/`, `Spectrum/`, plus `Contracts/`.
  `Contracts/` holds only what several features or the UI share: limits, shared interfaces.
  Code of a single feature goes into that feature's folder; ask before creating a new top-level folder
- Namespace matches the folder: `RubyGraphCalculator.Core.Angles`
