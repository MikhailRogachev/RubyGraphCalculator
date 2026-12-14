# `RubyGraphCalculator.UI.Services`, `.Behaviors`, `.Commands`

`RubyGraphCalculator.UI/Services/`, `Behaviors/`, `Commands/` — background calculation, the
session file, message boxes, chart drawing, window closing and commands. Plus logging (`App.xaml.cs`).

## `SignalAnalysisService`

Implements `ISignalAnalysisService` (Core). File: `Services/SignalAnalysisService.cs`.
`AnalyzeAsync(components, sampleRate, duration, cancellationToken)` runs, inside `Task.Run`,
`SignalGenerator.Sum` and then `Fft.Compute` on the sum, passing the token to both, and returns
`SignalAnalysis`. It calculates nothing itself. Its tests use the real Core (no mocks).

## Session

The session keeps the field **texts** (not numbers), so after loading the window looks exactly as
when it was saved. Chart data is never saved.

### `SessionData` and `SignalState` (sealed records)

`record SessionData(int Version, string SampleRateText, string DurationText, IReadOnlyList<SignalState> Signals)`

`record SignalState(string FrequencyText, string AmplitudeText, string PhaseText, bool IsPhaseEnteredInRadians, bool IsPhaseShownInRadians)`
— the phase is saved as entered plus the unit it is shown in: 450° switched to radians is saved as
"450", entered in degrees, shown in radians.

### `ISessionStore` (interface)

| Member | Description |
|---|---|
| `SessionLoadResult Load()` | Never throws |
| `void Save(SessionData data)` | May throw `IOException` |
| `void Delete()` | No file → does nothing; may throw `IOException` |
| `bool Exists` | The session file exists |

`record SessionLoadResult(SessionData? Data, string? Error)` — no file → both null; a read error,
broken JSON or a wrong version → `Error` is set.

### `JsonSessionStore`

`JsonSessionStore(string folder)` — file `session.json` in `folder`, `System.Text.Json`, camelCase,
indented, `"version": 1`. The application passes `%AppData%\RubyGraphCalculator\data`.
`Save` creates the folder, writes `session.json.tmp` and moves it over `session.json`, so a crash
never leaves half a file. `Load` errors (passed to the user after "The saved session could not be
loaded: "):

| Error text | When |
|---|---|
| "The session file cannot be read: <reason>" | The file cannot be read |
| "The session file is damaged: <reason>" | Invalid JSON |
| "The session file is empty." | The JSON is empty (`null`) |
| "The session file has an unsupported version: <n>." | Version is not 1 |
| "The session file has no sample rate or duration." | A common field is missing |
| "The session file has no signal list." | `signals` is missing |
| "The session file has <n> signals; at most 4 are allowed." | More than 4 signals |
| "Signal <n> in the session file is incomplete." | A signal field is missing |

## Dialogs

`IDialogService`: `DialogAnswer Ask(string message, DialogButtons buttons)` and
`void Show(string message)`. `enum DialogButtons { OkCancel, YesNoCancel }`,
`enum DialogAnswer { Ok, Yes, No, Cancel }`.
`MessageBoxDialogService` shows a WPF `MessageBox` with the caption "RubyGraphCalculator", owned by
the main window when there is one; closing the box with ✕ counts as `Cancel`. Tests mock the interface.

## Behaviors (attached properties)

| Behavior | Set on | Does |
|---|---|---|
| `SumChart.Data` (`ChartData?`) | top `WpfPlot` | Draws the sum as a ScottPlot Signal plot, `Period` = 1 / `SampleRate`; initial view X 0 … `InitialSpan`, Y ±`SumLimit` × 1.05; `null` → empty plot |
| `SpectrumChart.Data` (`ChartData?`) | bottom `WpfPlot` | Draws the spectrum as a Signal plot (`Period` = spectrum step, markers when zoomed in) and the number of each peak just above it; initial view X 0 … Nyquist, Y 0 … largest amplitude × 1.1 (0 … 1 if all are 0) |
| `ResetZoom.Plot` (`WpfPlot?`) | a "Reset zoom" button | Returns its plot to the initial view above (not "fit all data") |
| `ChartAxes.XLabel` / `YLabel` (`string?`) | a `WpfPlot` | Axis labels, shown on empty charts too; tick labels use "0.##########" with the invariant culture |
| `WindowClosing.Guard` (`bool`) | the `Window` | On `Closing`, if `DataContext` is an `ICloseGuard` and `CanClose()` is false, cancels the close |

The full peak texts ("1: 440.002 Hz · 1") are in the Spectrum header in XAML, bound to
`Charts.Peaks`, not on the chart, because they overlap when peaks are close.

## `RelayCommand`

The only `ICommand` implementation. File: `Commands/RelayCommand.cs`.

| Member | Description |
|---|---|
| `RelayCommand(Action execute, Func<bool>? canExecute = null)` | `canExecute` null → always enabled |
| `CanExecute(object? parameter)`, `Execute(object? parameter)` | `ICommand` |
| `RaiseCanExecuteChanged()` | Tells WPF to re-check `CanExecute` |

## Logging (Serilog, `App.xaml.cs`)

| Setting | Value |
|---|---|
| File | `%AppData%\RubyGraphCalculator\logs\log-<yyyyMMdd>.txt`, a new file each day, last 7 kept, Information and above |
| Debug window | Debug and above |
| Unhandled exceptions | Logged (UI thread: Error; any thread: Fatal, then the log is flushed) |

ViewModels receive `Serilog.ILogger` in the constructor so tests can mock it.

## Related

- [UI ViewModels](ui-viewmodels.md)
- [Architecture](../architecture.md#services-behaviors-commands-rubygraphcalculatoruiservices-behaviors-commands)
- Tests: `RubyGraphCalculator.UI.Tests/Services/` (`SignalAnalysisServiceTests.cs`, `JsonSessionStoreTests.cs`), `Commands/RelayCommandTests.cs`
