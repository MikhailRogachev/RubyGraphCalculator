# `RubyGraphCalculator.Core.Signals`

`RubyGraphCalculator.Core/Signals/` — generating a sampled sum of sine waves and the initial
time span of the top chart.

## `SineComponent` (sealed record)

`record SineComponent(double Frequency, double Amplitude, Angle Phase)` — one wave
amplitude · sin(2π · frequency · t + phase). File: `Signals/SineComponent.cs`.

| Parameter | Type | Unit / range | Description |
|---|---|---|---|
| `Frequency` | `double` | Hz, 40–30 000 | Frequency |
| `Amplitude` | `double` | 0.1–5 | Amplitude |
| `Phase` | `Angle` | any (normalized) | Initial phase |

The record does not check the ranges; `SignalGenerator.Sum` does.

## `Signal` (sealed record)

`record Signal(double[] Time, double[] Values)` — `Values[n]` is the value at `Time[n]` seconds.
File: `Signals/Signal.cs`.
**Throws:** `ArgumentNullException` for a null array; `ArgumentException` when the lengths differ.
Record equality compares the arrays by reference, not by content.

## `SignalGenerator` (static class)

File: `Signals/SignalGenerator.cs`.

### `Sum(IReadOnlyList<SineComponent> components, int sampleRate, double duration, CancellationToken cancellationToken = default)`

Generates the sum of 1 to 4 sine waves on one time grid tₙ = n / sampleRate for n = 0 … N − 1,
where N = floor(duration · sampleRate + 1e−9). The epsilon keeps the last sample when the product
lands just below a whole number (0.7 s × 44 100 Hz = 30 869.999… → N = 30 870).

| Parameter | Type | Unit / range | Description |
|---|---|---|---|
| `components` | `IReadOnlyList<SineComponent>` | 1–4 items | Waves to add; equal frequencies are allowed |
| `sampleRate` | `int` | Hz, 1 000–192 000 | Samples per second |
| `duration` | `double` | s, 0.1–20 | Signal length |
| `cancellationToken` | `CancellationToken` | — | Checked every 4096 samples (from sample 0) |

**Returns:** `Signal`
**Throws:** `ArgumentException` when `components` is null, empty, has more than 4 items or a null
item; `ArgumentOutOfRangeException` (an `ArgumentException`) when a value is outside its range,
NaN or infinity; `ArgumentNullException` when a phase is null; `OperationCanceledException` when the
token is cancelled. Arguments are validated before the token is checked.

How it works: one pass over the samples, each sample adds up all components (no per-component
arrays). The phase of each sample is computed directly from n, never accumulated: the number of
cycles f · n / sampleRate is reduced to its fractional part before multiplying by 2π.
Frequencies above the Nyquist frequency are allowed: the signal is generated as is and aliases.

### `Sin(double frequency, double amplitude, Angle phase, int sampleRate, double duration)`

One sine wave; implemented as `Sum` with one component. Same ranges and exceptions, no token.

```csharp
var signal = SignalGenerator.Sum(
    [new SineComponent(440, 1, Angle.FromDegrees(0)),
     new SineComponent(900, 1, Angle.FromDegrees(0))],
    sampleRate: 24000, duration: 4);   // signal.Values.Length == 96000
```

## `SignalView` (static class)

File: `Signals/SignalView.cs`.

### `InitialSpan(IReadOnlyList<SineComponent> components, double duration)`

The time span (s) the top chart shows first: 5 periods of the lowest frequency, but not more than
the signal: min(5 / f_min, duration). 40 Hz → 0.125 s; 440 Hz → 5/440 s; 40 Hz with
duration 0.1 → 0.1 s.

**Returns:** `double` (seconds)
**Throws:** `ArgumentException` for invalid components or duration (validated like `Sum`).

## Related

- [Architecture: Signals](../architecture.md#signals-rubygraphcalculatorcoresignals)
- [Contracts: limits](core-contracts.md#signallimits-static-class)
- Tests: `RubyGraphCalculator.Core.Tests/Signals/SignalGeneratorTests.cs`, `SignalTests.cs`, `SignalViewTests.cs`
