# RubyGraphCalculator documentation

RubyGraphCalculator is a simulator for learning trigonometric functions and spectra: build a sum
of up to 4 sine waves and see the sum and its amplitude spectrum side by side, including what
happens above the Nyquist frequency (aliasing).

![Main window with two signals, the Sum of signals chart and the Spectrum chart](documentation/img/main-window-example.png)

## For users

- [User guide](documentation/user-guide.md): how to use the simulator, read the charts and save a session

## For developers

- [Architecture](documentation/architecture.md): the four projects, data flow, key decisions and glossary
- Reference:
  - [Core: angles and trigonometry](documentation/reference/core-angles-trigonometry.md) — `Angle`, `Trig`
  - [Core: signals](documentation/reference/core-signals.md) — `SignalGenerator`, `SineComponent`, `SignalView`
  - [Core: spectrum](documentation/reference/core-spectrum.md) — `Fft`, `PeakFinder`, `Aliasing`
  - [Core: contracts](documentation/reference/core-contracts.md) — `SignalLimits`, `SignalValidator`, `ISignalAnalysisService`
  - [UI: ViewModels](documentation/reference/ui-viewmodels.md) — `MainViewModel`, `SignalViewModel`, input and messages
  - [UI: services and behaviors](documentation/reference/ui-services-behaviors.md) — calculation service, session, dialogs, charts, logging
- How-to guides:
  - [Build and run](documentation/howto/build-and-run.md)
  - [Run the tests and the CI checks](documentation/howto/run-tests.md)
- [UI specification](documentation/ui-spec.md): the design the UI follows
- [Documentation settings](documentation/DOCS-CONFIG.md)

## Quick start

Requirements: .NET SDK 11.0.100 or a later 11.0 feature band (`global.json`), Windows 10
version 2004 or later.

```powershell
dotnet build
dotnet test
dotnet run --project RubyGraphCalculator.UI
```

## Projects

| Project | Purpose |
|---|---|
| `RubyGraphCalculator.Core` | Math library: angles, sine/cosine, signal generation, FFT, peaks, aliasing; no NuGet packages |
| `RubyGraphCalculator.UI` | WPF application (MVVM): window, ViewModels, ScottPlot charts, session file, logging |
| `RubyGraphCalculator.Core.Tests` | NUnit tests of Core |
| `RubyGraphCalculator.UI.Tests` | NUnit tests of the ViewModels, commands and services (with Moq) |

## Status and limitations

- Version 0.1 (`Directory.Build.props`); Windows only.
- Up to 4 sine waves; ranges in [Core: contracts](documentation/reference/core-contracts.md#signallimits-static-class).
- Screenshots still missing: a validation error, a Nyquist warning, a running calculation
  (marked `TODO: screenshot` in the user guide).
