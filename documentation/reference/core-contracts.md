# `RubyGraphCalculator.Core.Contracts`

`RubyGraphCalculator.Core/Contracts/` — what several Core features and the UI share: input
limits, validation results and the analysis contract.

## `SignalLimits` (static class)

All input limits, public constants, all bounds inclusive. File: `Contracts/SignalLimits.cs`.
Core and the UI use these constants and never copy the numbers.

| Name | Value | Unit | Meaning |
|---|---|---|---|
| `MinFrequency` | `40.0` | Hz | Lowest signal frequency |
| `MaxFrequency` | `30_000.0` | Hz | Highest signal frequency |
| `MinAmplitude` | `0.1` | — | Smallest amplitude |
| `MaxAmplitude` | `5.0` | — | Largest amplitude |
| `MinSampleRate` | `1_000` | Hz | Lowest sample rate |
| `MaxSampleRate` | `192_000` | Hz | Highest sample rate |
| `MinDuration` | `0.1` | s | Shortest duration |
| `MaxDuration` | `20.0` | s | Longest duration |
| `MinComponents` | `1` | — | Fewest sine waves in a sum |
| `MaxComponents` | `4` | — | Most sine waves in a sum |

## `SignalQuantity` (enum)

Which value was checked: `Frequency`, `Amplitude`, `SampleRate`, `Duration`, `ComponentCount`.

## `LimitCheck` (sealed record)

`record LimitCheck(SignalQuantity Quantity, double Value, double Min, double Max)` — the result of
checking one value. Data only; the UI builds the message text from it.

| Member | Type | Description |
|---|---|---|
| `IsValid` | `bool` | `Value >= Min && Value <= Max`; computed, so NaN is never valid |

## `SignalValidator` (static class)

Checks numbers against `SignalLimits`. Never throws and never returns a message. File:
`Contracts/SignalValidator.cs`.

| Method | Checks |
|---|---|
| `CheckFrequency(double frequency)` | 40–30 000 Hz |
| `CheckAmplitude(double amplitude)` | 0.1–5 |
| `CheckSampleRate(int sampleRate)` | 1 000–192 000 Hz |
| `CheckDuration(double duration)` | 0.1–20 s |
| `CheckComponentCount(int count)` | 1–4 |

**Returns:** `LimitCheck`

```csharp
var check = SignalValidator.CheckFrequency(50000);
// check.IsValid == false; check.Min == 40; check.Max == 30000
// UI: RangeErrorMessages.Format(check) → "Frequency must be between 40 and 30000 Hz"
```

Inside Core, the internal `LimitCheckGuard` turns a failed check into
`ArgumentOutOfRangeException` (ranges) or `ArgumentException` (component count), with a message
for developers and logs only.

## `ISignalAnalysisService` (interface)

File: `Contracts/ISignalAnalysisService.cs`. Core only declares it; the implementation is
`SignalAnalysisService` in the UI (see [UI services](ui-services-behaviors.md#signalanalysisservice)).

### `AnalyzeAsync(IReadOnlyList<SineComponent> components, int sampleRate, double duration, CancellationToken cancellationToken)`

Generates the sum of the components and computes its amplitude spectrum.

**Returns:** `Task<SignalAnalysis>`
**Throws (from the awaited task):** `ArgumentException` for invalid arguments;
`OperationCanceledException` when cancelled.

## `SignalAnalysis` (sealed record)

`record SignalAnalysis(Signal Signal, AmplitudeSpectrum Spectrum)` — the sum and its spectrum.

## Related

- [Architecture: Contracts](../architecture.md#contracts-rubygraphcalculatorcorecontracts)
- Tests: `RubyGraphCalculator.Core.Tests/Contracts/SignalValidatorTests.cs`
