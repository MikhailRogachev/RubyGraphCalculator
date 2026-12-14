# `RubyGraphCalculator.UI.ViewModels`

`RubyGraphCalculator.UI/ViewModels/` — the state and rules of the main window: input parsing and
error texts, signal cards, calculations, chart data, status texts, session and closing.
ViewModels never reference the View or ScottPlot types and never call `Task.Run`.

## `ViewModelBase` (abstract class)

Base of all ViewModels: `INotifyPropertyChanged` and `INotifyDataErrorInfo`, implemented by hand
(no MVVM library). File: `ViewModels/ViewModelBase.cs`.

| Member | Description |
|---|---|
| `PropertyChanged`, `ErrorsChanged` (events) | Standard WPF notifications |
| `HasErrors` | `true` while any property has an error |
| `GetErrors(string? propertyName)` | Errors of one property (shown as red text under the field) |
| `SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)` (protected) | Sets and raises `PropertyChanged` when the value changes |
| `SetInputText(...)` (protected) | Stores an input text; an empty text becomes "0" |
| `SetErrors(...)`, `ClearErrors(...)`, `HasErrorsFor(...)` (protected) | Manage per-property errors |

## `NumberInput` (static class)

Step 1 of input checking: is the text a number? Uses `CultureInfo.InvariantCulture` (decimal
separator is always a dot). File: `ViewModels/NumberInput.cs`.

| Method | Use | Errors |
|---|---|---|
| `TryParseNumber(string text, out double value, out string? error)` | Frequency, amplitude, phase, duration | "Use a dot as the decimal separator" (text with a comma); "Enter a number" (anything else that is not a finite number, including "NaN" and "Infinity") |
| `TryParseWholeNumber(string text, out int value, out string? error)` | Sample rate | as above, plus "Enter a whole number" (e.g. "44100.5", "1e4") |

Exponent form (`1e3`) is accepted by `TryParseNumber`.

## `RangeErrorMessages` (static class)

Step 2: the only place that turns a failed `LimitCheck` (Core) into a message. File:
`ViewModels/RangeErrorMessages.cs`.

### `Format(LimitCheck check)`

| `check.Quantity` | Message |
|---|---|
| `Frequency` | "Frequency must be between 40 and 30000 Hz" |
| `Amplitude` | "Amplitude must be between 0.1 and 5" |
| `SampleRate` | "Sample rate must be between 1000 and 192000 Hz" |
| `Duration` | "Duration must be between 0.1 and 20 s" |

**Throws:** `ArgumentNullException` when `check` is null; `ArgumentOutOfRangeException` for
`ComponentCount` (it has no input field).

## `SignalViewModel` (sealed class)

One signal card. File: `ViewModels/SignalViewModel.cs`.

### Constructor `SignalViewModel(Action<SignalViewModel> remove, Func<bool>? canRemove = null)`

`remove` is called by `RemoveCommand`; `canRemove` (null → always true) becomes its `canExecute`.
**Throws:** `ArgumentNullException` when `remove` is null.
A new card has the texts "440" (Hz), "1" and "0" (degrees).

### Members

| Member | Type | Description |
|---|---|---|
| `Number` | `int` | Card number, set by `MainViewModel` |
| `Title` | `string` | "Signal {Number}" |
| `FrequencyText`, `AmplitudeText`, `PhaseText` | `string` | Field texts; parsed and validated on set |
| `IsPhaseInDegrees`, `IsPhaseInRadians` | `bool` | The two phase unit radio buttons; setting one clears the other. Degrees by default |
| `PhaseHint` | `string` | "= 90.000°" or "= 1.571 rad" when the normalized angle differs from the entered value (both rounded to 3 decimals); otherwise "" and also "" while the phase has an error |
| `RemoveCommand` | `RelayCommand` | Removes the card |
| `ValueCommitted` | `event EventHandler?` | Raised when a field gets a new valid value |
| `ToComponent()` | `SineComponent?` | The card as a Core component, or null if it has errors |
| `GetState()` | `SignalState` | The card for the session file |
| `Restore(SignalState state)` | `void` | Restores a card from the session; never raises `ValueCommitted` |

Rules:

- `ValueCommitted` compares with the last valid value, not the previous text: 440 → 440.0 or
  440 → abc → 440 raises nothing. For the phase it compares the normalized angle (90° → 450° raises nothing).
- Switching the phase unit converts the entered value with `Angle.DegreesToRadians` /
  `Angle.RadiansToDegrees` without normalizing, shows it with 3 decimals, and keeps the exact value:
  450° → 7.854 rad → 450° (never 449.999°). It never starts a recalculation.

## `MainViewModel` (sealed class, implements `ICloseGuard`)

The main window. File: `ViewModels/MainViewModel.cs`.

### Constructor `MainViewModel(ISignalAnalysisService service, ILogger logger, ISessionStore store, IDialogService dialogs)`

**Throws:** `ArgumentNullException` when an argument is null. `ILogger` is `Serilog.ILogger`.

### Properties

| Property | Type | Description |
|---|---|---|
| `Signals` | `ObservableCollection<SignalViewModel>` | 0 to 4 cards, numbered 1 … n without gaps |
| `SampleRateText` | `string` | Default "10000" (Hz), whole number |
| `DurationText` | `string` | Default "1" (s) |
| `IsCalculating` | `bool` | `true` while a calculation runs |
| `Charts` | `ChartData?` | Data of both charts; `null` = empty charts |
| `NyquistWarnings` | `IReadOnlyList<string>` | One line per card above or exactly at Nyquist |
| `StatusText` | `string` | "Ready", "Calculating…" or "Calculation failed" |
| `SampleCountText` | `string` | "Samples: N" from `Charts`; "" while `Charts` is null |
| `SpectrumStepText` | `string` | "Spectrum step: X Hz" (`0.###`) from `Charts`; "" while null |
| `SessionStatusText` | `string` | "Unsaved changes" or "" |

### Commands

| Command | Enabled when | Does |
|---|---|---|
| `AddSignalCommand` | not calculating and fewer than 4 cards | Adds a card with the default values |
| `CancelCalculationCommand` | calculating | Cancels the calculation; both charts are cleared |
| `ClearScreenCommand` | not calculating and at least 1 card | Removes all cards; sample rate, duration and the saved file stay |
| `DeleteSavedSessionCommand` | the session file exists | Asks "Delete the saved session? This cannot be undone." (OK/Cancel), deletes the file; the screen stays |

### Methods

| Method | Description |
|---|---|
| `LoadSession()` | Called once on start. Restores the cards and runs one calculation. A load error is shown as "The saved session could not be loaded: <error>" and logged as a Warning; the screen stays clean |
| `CanClose()` | Called when the window closes (see below). Returns `true` if it may close |

### When a calculation starts

After a card's `ValueCommitted`, a new valid sample rate or duration, adding or removing a card.
It runs only with at least 1 card and no field error. With 0 cards `Charts` becomes `null`; with an
error nothing happens and the charts keep the last valid result. The service gets a snapshot
(`SineComponent[]`), never the live collection. A cancel clears the charts and logs at Debug;
any other exception clears the charts, sets "Calculation failed" and logs at Error.

### Nyquist warnings

Recomputed after every event that can start a calculation and when a card's errors change. Only
cards without errors and the last valid sample rate are used. Texts (numbers with `0.###`):

- "Signal 3: 6000 Hz is above the Nyquist frequency (5000 Hz). In the spectrum it appears at 4000 Hz (aliasing)."
- "Signal 1: 5000 Hz is exactly the Nyquist frequency. Its samples depend on the phase: at 0° they are all zero."

### Closing (`CanClose`)

Checked in this order:

1. Calculating → "Cancel the calculation first"; the window stays open.
2. Any field error → "The window will close" (OK/Cancel); nothing is saved.
3. Differs from the saved session (or from the defaults "10000", "1", no cards, when there is
   none) → "Save the session?" (Yes/No/Cancel). Yes saves (with no cards it deletes the file);
   No closes; Cancel stays. A failed save shows "The session could not be saved: <reason>",
   logs an Error and keeps the window open.

"Differs" compares the JSON text of the current session with the last saved or loaded one.

## `ChartData` and `PeakLabel` (sealed records)

`record ChartData(double[] SumValues, double SampleRate, double SumLimit, double[] SpectrumFrequencies, double[] SpectrumAmplitudes, double InitialSpan, IReadOnlyList<PeakLabel> Peaks)`
— one object for both charts, so they always show the same calculation. `SumLimit` is the sum of
the amplitudes (fixed Y axis of the top chart); `InitialSpan` comes from `SignalView.InitialSpan`.

`record PeakLabel(double Frequency, double Amplitude, string Text, int Number)` — `Text` is
"<frequency> Hz · <amplitude>" with `0.###` (e.g. "440.002 Hz · 1"); `Number` is 1 … 4, largest first.

## `ICloseGuard` (interface)

`bool CanClose()` — implemented by `MainViewModel`, called by the `WindowClosing.Guard` behavior.

## Related

- [UI services and behaviors](ui-services-behaviors.md)
- [UI specification](../ui-spec.md)
- Tests: `RubyGraphCalculator.UI.Tests/ViewModels/` (`MainViewModelTests.cs`, `SignalViewModelTests.cs`, `NumberInputTests.cs`, `RangeErrorMessagesTests.cs`, `ViewModelBaseTests.cs`)
