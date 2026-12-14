# Architecture

## Overview

RubyGraphCalculator is a WPF desktop simulator for learning how a signal turns into a
spectrum. The user builds a sum of up to 4 sine waves; the window shows the sum on top and
its amplitude spectrum below. The solution (`RubyGraphCalculator.slnx`) has four projects:
a math library (`RubyGraphCalculator.Core`), the WPF application (`RubyGraphCalculator.UI`)
and one NUnit test project for each. When the user leaves a changed field, the ViewModel
validates the input, takes a snapshot of the signals and asks a background service to generate
the sum and run the FFT; the result comes back on the UI thread and both charts are redrawn
from one `ChartData` object.

```mermaid
flowchart LR
    View["Views/MainWindow.xaml<br/>+ Behaviors"] -- bindings, commands --> VM["ViewModels<br/>MainViewModel, SignalViewModel"]
    VM --> Svc["Services<br/>SignalAnalysisService, JsonSessionStore,<br/>MessageBoxDialogService"]
    VM -- validation, peaks, aliasing --> Core
    Svc -- Sum, Fft.Compute --> Core["RubyGraphCalculator.Core<br/>Angles, Trigonometry, Signals,<br/>Spectrum, Contracts"]
```

## Projects

| Project | Target framework | Responsibility | References |
|---|---|---|---|
| `RubyGraphCalculator.Core` | `net10.0` | All math: angles, sine/cosine, signal generation, FFT, peaks, aliasing, input limits | none (no NuGet packages) |
| `RubyGraphCalculator.UI` | `net10.0-windows10.0.19041.0` (`WinExe`, WPF) | Window, ViewModels, charts, session file, logging | Core; ScottPlot.WPF, Serilog, Serilog.Sinks.Debug, Serilog.Sinks.File |
| `RubyGraphCalculator.Core.Tests` | `net10.0` | NUnit tests of Core | Core; NUnit, NUnit3TestAdapter, Microsoft.NET.Test.Sdk |
| `RubyGraphCalculator.UI.Tests` | `net10.0-windows10.0.19041.0` | NUnit tests of ViewModels, commands and services | UI; NUnit, Moq |

Package versions are set centrally in `Directory.Packages.props`; the version number
(`0.1.<build>`) comes from `Directory.Build.props`; the SDK (`11.0.100`, roll forward to the
latest feature band) from `global.json`.

## Components

### Angles (`RubyGraphCalculator.Core/Angles/`)

- **Responsibility:** `Angle`, an angle that always carries its unit; stored in radians, normalized to [0°, 360°).
- **Used by:** Trigonometry, Signals, the signal card ViewModel.
- **Details:** [reference](reference/core-angles-trigonometry.md)

### Trigonometry (`RubyGraphCalculator.Core/Trigonometry/`)

- **Responsibility:** `Trig.Sin` / `Trig.Cos` computed with a Taylor series, without `Math.Sin`.
- **Used by:** Signals (sample values), Spectrum (FFT twiddle factors).
- **Details:** [reference](reference/core-angles-trigonometry.md)

### Signals (`RubyGraphCalculator.Core/Signals/`)

- **Responsibility:** sampling a sum of sine waves on one time grid; the initial time span of the top chart.
- **Depends on:** Angles, Trigonometry, Contracts.
- **Details:** [reference](reference/core-signals.md)

### Spectrum (`RubyGraphCalculator.Core/Spectrum/`)

- **Responsibility:** radix-2 FFT and amplitude spectrum, peak search, Nyquist and aliasing checks.
- **Depends on:** Angles, Trigonometry, Contracts.
- **Details:** [reference](reference/core-spectrum.md)

### Contracts (`RubyGraphCalculator.Core/Contracts/`)

- **Responsibility:** what several parts share: input limits (`SignalLimits`), validation
  results (`SignalValidator`, `LimitCheck`), the analysis contract (`ISignalAnalysisService`).
- **Used by:** every Core folder and the UI.
- **Details:** [reference](reference/core-contracts.md)

### ViewModels (`RubyGraphCalculator.UI/ViewModels/`)

- **Responsibility:** input parsing and error texts, the signal cards, starting and cancelling
  calculations, Nyquist warnings, chart data, status bar texts, the session and closing rules.
- **Depends on:** Core, Services (through interfaces), Serilog `ILogger`.
- **Details:** [reference](reference/ui-viewmodels.md)

### Services, Behaviors, Commands (`RubyGraphCalculator.UI/Services/`, `Behaviors/`, `Commands/`)

- **Responsibility:** background calculation, session file, message boxes; attached behaviors
  that draw the ScottPlot charts and guard window closing; `RelayCommand`.
- **Details:** [reference](reference/ui-services-behaviors.md)

### View and composition root (`RubyGraphCalculator.UI/Views/`, `App.xaml.cs`)

- `MainWindow.xaml` holds only bindings, commands and attached behaviors; its code-behind only
  calls `InitializeComponent`.
- `App.OnStartup` configures Serilog, creates `SignalAnalysisService`, `JsonSessionStore`
  (`%AppData%\RubyGraphCalculator\data`), `MainViewModel` and `MessageBoxDialogService`,
  shows `MainWindow`, then calls `MainViewModel.LoadSession()`. There is no DI container.

## Data flow

1. The user edits a field and leaves it. WPF writes the text to `SignalViewModel.FrequencyText`
   (or another field) because input bindings use `UpdateSourceTrigger=LostFocus`.
2. `NumberInput` parses the text with `CultureInfo.InvariantCulture`; `SignalValidator` (Core)
   checks the range; `RangeErrorMessages` turns a failed `LimitCheck` into the red message.
3. If the value is valid and differs from the last valid one, the card raises `ValueCommitted`.
4. `MainViewModel` recomputes `NyquistWarnings` (`Aliasing`), then, if there is at least one card
   and no field has an error, takes a snapshot (`SineComponent[]`) and calls
   `ISignalAnalysisService.AnalyzeAsync` with a new `CancellationTokenSource`.
5. `SignalAnalysisService` runs `SignalGenerator.Sum` and `Fft.Compute` inside `Task.Run`.
6. After the `await` (on the UI thread) `MainViewModel` adds `SignalView.InitialSpan` and the peaks
   from `PeakFinder.Find`, and sets `Charts` (a `ChartData`).
7. The behaviors `SumChart.Data` and `SpectrumChart.Data`, bound to `Charts`, redraw the two
   `WpfPlot` controls; the status bar shows "Samples" and "Spectrum step" from the same data.

## Key decisions

| Decision | Why | Source |
|---|---|---|
| Core implements its own sine, cosine and FFT; no NuGet packages | Learning project: every algorithm must be custom-built and independent of third-party packages | root `CLAUDE.md`, `RubyGraphCalculator.Core/CLAUDE.md` |
| CI fails if Core calls `Math.Sin`, `Math.Cos` or similar | Tests compare `Trig` with `Math.Sin`, so calling `Math.Sin` would pass every test; only a direct check enforces the rule | comment in `.github/workflows/ci.yml` |
| No `System.Numerics.Complex` in the FFT | Its `Exp`/`FromPolarCoordinates` call `Math.Sin`/`Math.Cos` internally | `RubyGraphCalculator.Core/CLAUDE.md` |
| Angles are an `Angle` type, never a bare `double` | The unit must always be explicit (degrees in the UI, radians in the algorithms) | root `CLAUDE.md` |
| Iterative in-place radix-2 FFT, not recursive | A recursive version allocates many temporary arrays at 4 194 304 points | `RubyGraphCalculator.Core/CLAUDE.md` |
| The sum is generated in one pass | Separate arrays per component would allocate about 250 MB at 4 × 20 s × 192 kHz | `RubyGraphCalculator.Core/CLAUDE.md` |
| Sample phase from the fractional number of cycles | 2π·f·t reaches millions of radians for long signals and loses precision | comment in `Signals/SignalGenerator.cs` |
| Frequencies above Nyquist are allowed | Learning purpose: the spectrum shows aliasing, the UI only warns | root `CLAUDE.md` |
| Peaks are not "fixed" to the input amplitude | Scalloping and spectral leakage are expected for frequencies between spectrum points | `RubyGraphCalculator.Core/CLAUDE.md` |
| Calculation in the background, cancellable | Up to 3.84 million samples; the window stays responsive | `ui-spec.md` section 9 |
| Validation returns data, the UI writes texts | Core has no UI texts; messages are built in one place (`RangeErrorMessages`) | `RubyGraphCalculator.Core/CLAUDE.md`, `RubyGraphCalculator.UI/CLAUDE.md` |
| Session stores field texts, not numbers | After loading the window looks exactly as when saved (450° stays 450°) | `RubyGraphCalculator.UI/CLAUDE.md` |
| Session and logs in `%AppData%\RubyGraphCalculator` | The program folder can be read-only (`C:\Program Files`) | `ui-spec.md` section 10, `RubyGraphCalculator.UI/CLAUDE.md` |
| Charts drawn with the ScottPlot Signal plot type | Signals and spectra have millions of evenly spaced points; Scatter or stems would be slow | `ui-spec.md` section 5 |
| UI targets `net10.0-windows10.0.19041.0` | ScottPlot needs SkiaSharp.Views.WPF, which needs Windows 10 2004+ (otherwise NU1701) | root `CLAUDE.md` |

## Glossary

| Term | Meaning in this project | Code |
|---|---|---|
| Angle | A phase value that always carries its unit; stored in radians, normalized to [0°, 360°) | `Angle` |
| Signal (UI) | One sine wave the user adds as a card: frequency, amplitude, phase | `SignalViewModel` |
| Sine component | The Core form of one sine wave | `SineComponent` |
| Sum of signals | The sampled sum of all components on one time grid (top chart) | `Signal`, `SignalGenerator.Sum` |
| Sample rate | Samples per second (Hz), common to all signals; default 10000 Hz | `MainViewModel`, `SignalLimits` |
| Duration | Length of the generated signal in seconds; default 1 s | `MainViewModel`, `SignalLimits` |
| Nyquist frequency | Sample rate / 2; the last frequency of the spectrum | `AmplitudeSpectrum.NyquistFrequency` |
| Aliasing | A frequency above Nyquist appears mirrored below it in the spectrum | `Aliasing` |
| Spectrum | Amplitude per frequency from 0 Hz to Nyquist (bottom chart) | `AmplitudeSpectrum` |
| Spectrum step | Distance between spectrum points: sample rate / padded length | `MainViewModel.SpectrumStepText` |
| Zero-padding | Extending the signal with zeros to the next power of two before the FFT | `Fft.Compute` |
| Peak | A local maximum of the spectrum above 10 % of the largest, at most 4 | `PeakFinder`, `SpectrumPeak`, `PeakLabel` |
| Limits | Allowed input ranges, all bounds inclusive | `SignalLimits`, `SignalValidator` |
| Session | The saved field texts of the window, restored on the next start | `SessionData`, `JsonSessionStore` |
