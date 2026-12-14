# RubyGraphCalculator.UI
- Detailed UI behaviour (layout, phase display, validation, calculation, session): see `documentation/ui-spec.md`.
  Read it before changing any UI behaviour. The UI language is English
- Allowed packages: `ScottPlot.WPF`, `Serilog`, `Serilog.Sinks.File`, `Serilog.Sinks.Debug`.
  Other packages — only upon explicit request.
- No calculations are written here: `RubyGraphCalculator.UI` only calls classes and interfaces from `RubyGraphCalculator.Core`.
- The user selects degrees or radians in the UI (degrees by default). The ViewModel creates `Angle`
  with the chosen unit and passes it to `RubyGraphCalculator.Core`.

## Number input and display
- The decimal separator is always a dot. Parse and format every number with `CultureInfo.InvariantCulture`,
  never with the Windows settings: `double.Parse`/`TryParse`/`ToString` without a culture use them and break
  on computers with a comma separator. No thousands separators
- Input is checked in two steps. 1) The UI checks that the text is a number. 2) `SignalValidator` (Core)
  checks that the number is allowed. The UI never checks ranges itself
- Input errors (step 1): a comma → "Use a dot as the decimal separator"; any other non-number →
  "Enter a number"; the sample rate must be a whole number: it is parsed with `int.TryParse(text,
  NumberStyles.Integer, CultureInfo.InvariantCulture)`, so "44100.5" and "1e4" → "Enter a whole number"
- An empty field counts as 0: the field then shows "0", and the value goes to step 2
  (so an empty phase field becomes 0°, which is allowed)
- Range errors (step 2): the UI writes the message from the data returned by `SignalValidator`,
  for example "Frequency must be between 40 and 30000 Hz"
- Range messages are built only by `ViewModels/RangeErrorMessages.Format(LimitCheck)`, never inside a ViewModel:
  "Frequency must be between 40 and 30000 Hz", "Amplitude must be between 0.1 and 5",
  "Sample rate must be between 1000 and 192000 Hz", "Duration must be between 0.1 and 20 s"
- Parsing is shared: `ViewModels/NumberInput` (static) turns a text into a number or an input error
  (`TryParseNumber` for decimals, `TryParseWholeNumber` for the sample rate). `SignalViewModel` and `MainViewModel`
  both use it; no ViewModel has its own parsing code

## MVVM
- No third-party MVVM libraries. `INotifyPropertyChanged` is implemented manually.
- All ViewModels inherit from `ViewModelBase` (`SetProperty` + `[CallerMemberName]`).
- Commands — only via custom `RelayCommand`. Do not create new `ICommand` implementations.
- ViewModel does not access the View and does not reference `ScottPlot` types.
  Data for charts is provided as `double[]` / `double[,]`.
- `ViewModelBase` also implements `INotifyDataErrorInfo`: SetErrors(propertyName, errors) /
  ClearErrors(propertyName), HasErrors, ErrorsChanged. Every ViewModel reports input errors this way;
  the View shows them as red text under the field

## Signal card (`SignalViewModel`)
- Input fields are text properties (`FrequencyText`, `AmplitudeText`, `PhaseText`): the ViewModel parses them
  (see "Number input and display") so it can report errors for any text, and the phase shows what was entered
- A new card is filled with working values: 440 Hz, amplitude 1.0, phase 0°
- Switching the phase unit converts the entered value to the other unit without normalizing it and shows it
  with 3 decimals. The exact value is kept separately from the text: switching back without editing restores
  exactly what the user entered (450° → 7.854 rad → 450°, never 449.999°). Editing the field in the new unit
  makes the newly entered number the exact value. Switching the unit never starts a recalculation
- The card removes itself through an `Action<SignalViewModel>` that `MainViewModel` passes to its constructor;
  the remove button is the card's own `RelayCommand`
- The constructor has an optional second parameter `Func<bool>? canRemove` (null → always true); it becomes
  the `canExecute` of `RemoveCommand`. `MainViewModel` passes `() => !IsCalculating` and calls
  `RemoveCommand.RaiseCanExecuteChanged()` on every card when a calculation starts and ends
- When the user leaves a field whose value changed and the new value is valid, the card raises
  `ValueCommitted`; `MainViewModel` subscribes to it to start a recalculation
- The card number ("Signal 1 … 4") is set by `MainViewModel`; the card only shows it
- Only finite numbers are numbers: "NaN", "Infinity" and similar texts → "Enter a number". Exponent form (`1e3`) is allowed
- Default texts are what `ToString(CultureInfo.InvariantCulture)` gives: "440", "1", "0"
- The phase hint (`PhaseHint`, e.g. "= 90.000°" or "= 1.571 rad") is shown only when the normalized value and the
  entered value differ after rounding both to 3 decimals; otherwise it is an empty string. Compare rounded values,
  never raw doubles: a degrees → radians → degrees round trip can turn 90 into 90.00000000000001.
  Examples: 450 → "= 90.000°"; 90 and -0 → no hint; 360 → "= 0.000°"; -90 → "= 270.000°"
- Unit conversion is done by `Angle.DegreesToRadians` / `Angle.RadiansToDegrees` (Core), never by multiplying in the UI
- The phase unit is two `bool` properties for the two radio buttons: `IsPhaseInDegrees` and `IsPhaseInRadians`.
  Setting one to true sets the other to false. No value converters
- If the phase field has an error when the unit is switched, the text and the error stay; only the unit changes
- `ValueCommitted` compares the new value with the last valid value of that field, not with the previous text:
  440 → 440.0 and 440 → abc → 440 raise nothing (the charts already show 440)
- For the phase, `ValueCommitted` compares the normalized angle: 0 → 360 or 90° → 450° raise nothing
  (the charts do not change). While the phase field has an error, `PhaseHint` is empty
- `SineComponent? ToComponent()` returns the card's component, or null if the card has errors
- `Number` has a public setter (set by `MainViewModel`); `Title` is "Signal {Number}" and changes with it

## Main window (`MainViewModel`)
- Holds the signal cards (`ObservableCollection<SignalViewModel> Signals`, 0 to 4) and the common fields
  `SampleRateText` (default "10000") and `DurationText` (default "1"), parsed and validated like the card fields.
  On first launch there are no cards
- `AddSignalCommand` adds a card with the default values; disabled with 4 cards. Each card gets the remove action;
  after a removal the cards are renumbered 1 … n without gaps
- A calculation starts after: a card raises `ValueCommitted`, a common field commits a new valid value,
  a card is added, a card is removed. It runs only if there is at least one card and no field (cards and common
  fields) has an error. With 0 cards the charts are cleared and nothing is calculated. With an error nothing
  happens: the charts keep the last valid result
- The service gets a snapshot: a new array of `ToComponent()` of all cards, never the live collection
- `StartCalculation()` is private and never throws: it awaits the service inside try/catch.
  `OperationCanceledException` → charts cleared, logged at Debug. Any other exception → charts cleared,
  logged at Error, the status shows "Calculation failed". The calculation `Task` is never left unobserved
- Never `ConfigureAwait(false)` in ViewModels: the code after `await` must run on the UI thread, because it sets
  bound properties. Unit tests cannot catch this (they have no SynchronizationContext)
- While calculating: `IsCalculating` is true; `AddSignalCommand` and every card's `RemoveCommand` are disabled
  (two calculations never run at the same time); only `CancelCalculationCommand` is enabled.
  The View disables the fields through `IsCalculating`
- Chart data is one property `ChartData? Charts` with `record ChartData(double[] SumValues, double SampleRate,
  double SumLimit, double[] SpectrumFrequencies, double[] SpectrumAmplitudes, double InitialSpan,
  IReadOnlyList<PeakLabel> Peaks)` in `ViewModels/`, `record PeakLabel(double Frequency, double Amplitude, string Text, int Number)`; `Number` is 1 … 4
  in the order of `Peaks` (largest first).
  `InitialSpan` comes from `SignalView.InitialSpan` (Core) for the snapshot components and duration.
  `Peaks` come from `PeakFinder.Find(spectrum, duration)` (Core) with the snapshot duration, called in `MainViewModel` after `await` (one pass, a few ms; the
  `SignalAnalysis` contract does not change). Label text: "<frequency> Hz · <amplitude>", both "0.###",
  e.g. "440.002 Hz · 0.998"; the same order as `PeakFinder` returns.
  `SumLimit` is the sum of the amplitudes (fixed Y axis of the top chart). `null` means empty charts.
  One property, so both charts always show the same calculation
- `StatusText`: "Ready" (also at start and after a cancel), "Calculating…" while it runs, "Calculation failed"
  after an error until the next calculation starts
- `IReadOnlyList<string> NyquistWarnings`: one line per card whose frequency is above Nyquist
  (`Aliasing.IsAboveNyquist`, `Aliasing.ApparentFrequency` from Core; the UI calculates nothing):
  "Signal 3: 6000 Hz is above the Nyquist frequency (5000 Hz). In the spectrum it appears at 4000 Hz (aliasing)."
  A card exactly at Nyquist (`Aliasing.IsAtNyquist`) gets its own line, in the same list and card order:
  "Signal 1: 5000 Hz is exactly the Nyquist frequency. Its samples depend on the phase: at 0° they are all zero."
  Recomputed at once after every event that can start a calculation (card commit, sample rate commit, add, remove)
  and when a card's errors change (`ErrorsChanged`), not after the calculation. Without `ErrorsChanged` a warning
  would stay while the field shows an error, and would not come back when the field is fixed to its last valid value
  (that raises no `ValueCommitted`). Only cards without errors and the last valid sample rate are used; the current card
  numbers are used. The property is replaced by a new list each time and raises PropertyChanged
- Numbers in messages for the user are formatted with `0.###` and `CultureInfo.InvariantCulture`:
  6000, 22050.5, 3999.5 (no trailing zeros, no thousands separators)
- Status bar: `SampleCountText` ("Samples: 10000") and `SpectrumStepText` ("Spectrum step: 0.61 Hz") are taken
  from `Charts` (the shown calculation, not the input fields): the length of `SumValues` and
  `SpectrumFrequencies[1]`. Both are "" while `Charts` is null, and change together with `Charts`
- Not in this step: session, "session changed" in the status bar, closing dialogs

## Calculation service (`Services/SignalAnalysisService`)
- Implements `ISignalAnalysisService` from `RubyGraphCalculator.Core/Contracts`. It calculates nothing itself:
  it calls `SignalGenerator.Sum`, then `Fft.Compute` on the sum, and returns `SignalAnalysis`
- The work runs on a background thread: `AnalyzeAsync` wraps it in `Task.Run` and passes the token on to
  `Sum` and `Fft.Compute`. ViewModels never call `Task.Run` and never create threads: they `await` the service,
  so the result comes back on the UI thread
- Tests of `SignalAnalysisService` use the real Core (no mocks). `MainViewModel` tests mock `ISignalAnalysisService` with Moq

## Session (`Services/`, documentation/ui-spec.md section 10)
- `ISessionStore`, `SessionData`, `SignalState`, `SessionLoadResult`, `IDialogService` live in `UI/Services` next to
  their implementations. Not in Core: they describe the window (field texts, dialogs), not the math
- `record SessionData(int Version, string SampleRateText, string DurationText, IReadOnlyList<SignalState> Signals)`,
  `record SignalState(string FrequencyText, string AmplitudeText, string PhaseText, bool IsPhaseEnteredInRadians,
  bool IsPhaseShownInRadians)`. Texts, not numbers: after loading the window looks exactly as when it was saved
- The phase is saved as entered (`PhaseText` = the entered text, `IsPhaseEnteredInRadians` = its unit) plus the
  shown unit. 450° switched to rad is saved as "450", entered in degrees, shown in radians; loading enters 450°
  and then switches to rad, so switching back gives "450", never "449.998". `SignalViewModel` has
  `SignalState GetState()` and a way to restore a card from a `SignalState`
- `ISessionStore`: `SessionLoadResult Load()`, `void Save(SessionData)`, `void Delete()`, `bool Exists`.
  `record SessionLoadResult(SessionData? Data, string? Error)`: no file → both null; read error, broken JSON or
  a version other than 1 → `Error` set. `Load` never throws
- `JsonSessionStore(string folder)`: file `session.json`, `System.Text.Json`, camelCase, indented, `"version": 1`.
  The app passes `%AppData%\RubyGraphCalculator\data`; tests pass a temporary folder. `Save` creates the folder,
  writes a temporary file and then moves it over `session.json`, so a crash never leaves half a file.
  `Delete` with no file does nothing. `Save` and `Delete` may throw `IOException`; the ViewModel catches, logs
  an Error and shows a message
- "Differs from the saved session" compares the JSON text of the current `SessionData` with the JSON text of the
  last saved or loaded one (records compare lists by reference, so record equality would always say "changed").
  The status bar shows "Unsaved changes" or ""
- `IDialogService`: `DialogAnswer Ask(string message, DialogButtons buttons)` and `void Show(string message)`;
  `enum DialogButtons { OkCancel, YesNoCancel }`, `enum DialogAnswer { Ok, Yes, No, Cancel }`.
  The implementation uses `MessageBox`; tests mock the interface
- `ViewModels/ICloseGuard { bool CanClose(); }` is implemented by `MainViewModel`. `Behaviors/WindowClosing.Guard`
  (attached bool on a `Window`) handles `Closing`: if `DataContext` is an `ICloseGuard` and `CanClose()` returns
  false, it sets `e.Cancel = true`. The behavior never references `MainViewModel`. Dialogs shown inside `Closing`
  are modal, so the answer is known before the window decides to close
- Closing: `bool CanClose()` in `MainViewModel`, called by a behavior on `Window.Closing`, checked in this order:
  calculating → Show("Cancel the calculation first"), false; any field error → Ask("The window will close",
  OkCancel), no save; differs from saved → Ask("Save the session?", YesNoCancel): Yes saves (an empty session
  deletes the file instead), No keeps the saved one, Cancel → false. No saved session and an empty screen → no question
- "Clear screen" removes all cards (sample rate and duration stay), enabled only with cards; the file is not touched.
  "Delete saved session" asks "Delete the saved session? This cannot be undone." (OkCancel), enabled only when
  the file exists; the screen is not touched
- On start `App.OnStartup` creates the store and the dialog service and calls `MainViewModel.LoadSession()`:
  a loaded session restores the cards and calculates at once; `Error` → Show a message, log a Warning, clean screen
- Restoring a card: `SignalViewModel.Restore(SignalState)` parses the texts the normal way (errors are shown) but
  never raises `ValueCommitted`; then it sets the shown phase unit. `LoadSession()` creates all cards and starts
  one calculation at the end (none if any field has an error, as with normal input)
- With no saved session the reference for "Unsaved changes" is the default state ("10000", "1", no cards): any
  difference, even only the sample rate, counts as a change and is asked about on closing
- `SessionStatusText` ("Unsaved changes" or "") is recomputed after every change: any field text, a phase unit
  switch, add, remove, Clear screen, save, load, Delete saved session
- Save fails (`IOException` or `UnauthorizedAccessException`) → Show("The session could not be saved: <reason>"),
  log an Error, `CanClose()` returns false (the window stays open: the user chose to save)
- Messages: load error on start → "The saved session could not be loaded: <Error>" (and a Warning in the log);
  delete error → "The saved session could not be deleted: <reason>" (and an Error in the log)

## Main window view (`Views/MainWindow.xaml`)
- Title "RubyGraphCalculator"; Width 1280, Height 800, MinWidth 1024, MinHeight 768. Layout from `documentation/ui-spec.md` section 1:
  left a parameter panel of fixed width 340 inside a vertical `ScrollViewer`; right two charts one above the other
  ("Sum of signals" on top, "Spectrum" below), equal height; bottom a status bar across the whole width
- Code-behind only calls `InitializeComponent`. Everything else is bindings, commands and attached behaviors
- Parameter panel, top to bottom: a "Common parameters" block (Sample rate, Hz; Duration, s; the Nyquist warnings),
  the "+ Add signal" button, the signal cards (`ItemsControl` over `Signals` with a `DataTemplate` for `SignalViewModel`)
- Text fields keep the default binding: `UpdateSourceTrigger=LostFocus` (a set means "the user left the field") and
  `ValidatesOnNotifyDataErrors=True`. Never use `UpdateSourceTrigger=PropertyChanged` on input fields
- An input error is a red `TextBlock` under its field, bound to `(Validation.Errors)/ErrorContent` of that `TextBox`
  (`ElementName`); it takes space only while `Validation.HasError` is true. Not a custom `Validation.ErrorTemplate`:
  an adorner is drawn on top and would cover the field below
- Converters: only the built-in `BooleanToVisibilityConverter`. Anything else (inverted bools, empty strings) is done
  with `Style` + `DataTrigger`. No custom converter classes
- While `IsCalculating` is true the input fields and phase unit radio buttons are disabled (a `DataTrigger`);
  the buttons follow their commands' `CanExecute`
- Phase unit: two `RadioButton`s bound to `IsPhaseInDegrees` / `IsPhaseInRadians`, in their own panel inside the card,
  without `GroupName`: a fixed `GroupName` in a `DataTemplate` would join the radio buttons of all cards into one group
- `PhaseHint` is a grey `TextBlock` under the phase field, collapsed while it is ""
- Status bar: `StatusText`, `SampleCountText`, `SpectrumStepText`, `SessionStatusText` (last, on the right of the
  spectrum step, same separator; empty while there are no changes), and the "Cancel calculation" button
  (`CancelCalculationCommand`), visible only while `IsCalculating`
- Each chart is a `WpfPlot` with a title and a "Reset zoom" button
- A "Session" block at the bottom of the parameter panel, after the cards: "Clear screen" and "Delete saved session"
  in one row, bound to `ClearScreenCommand` and `DeleteSavedSessionCommand`. Far from "+ Add signal" on purpose.
  `Window` has `WindowClosing.Guard="True"`

## Charts (ScottPlot)
- Charts are updated only via attached behaviors (`Behaviors/` folder).
  Code-behind is not used for charts.
- Use ScottPlot 5 (the latest stable 5.x when installing) and only the ScottPlot 5 API.
  ScottPlot 4 has a different API (for example `plot.AddSignal(...)` in 4 vs `plot.Add.Signal(...)` in 5):
  never follow ScottPlot 4 examples
- Signals can have millions of points: use the Signal plot type (made for evenly spaced data), not Scatter
- The spectrum is a Signal plot too (evenly spaced, `Period` = the spectrum step), with the built-in markers
  shown when zoomed in. Not `Lollipop`: up to 2 million points, one line each, would make zoom and pan slow
- Before using a ScottPlot member, check it exists in the installed version (5.1.59): the package XML docs
  in the NuGet cache. Do not guess member names
- Two attached behaviors in `Behaviors/`: `SumChart.Data` and `SpectrumChart.Data` (type `ChartData`), set on a
  `WpfPlot` and bound to `Charts`. On a change: clear the plot; for null refresh an empty plot; otherwise add the
  Signal, axis labels, limits (and peak texts for the spectrum) and call `Refresh()`
- Top chart: X label "Time, s", Y label "Value"; `Period` = 1 / `SampleRate`; initial view X 0 … `InitialSpan`,
  Y ±`SumLimit` × 1.05
- Bottom chart: X label "Frequency, Hz", Y label "Amplitude"; initial view X 0 … the last spectrum frequency
  (Nyquist), Y 0 … largest amplitude × 1.1 (0 … 1 if all are 0); for each `PeakLabel` only its `Number` just
  above its point. The full texts are a list "1: <Text>" in the Spectrum header (XAML, bound to `Charts.Peaks`),
  not on the chart: full texts overlap when peaks are close
- "Reset zoom" (a button in each chart header) returns to the initial view above, not to "fit all data".
  The behavior keeps the initial view of its plot; the button finds the plot through an attached property
  (e.g. `ResetZoom.Plot="{Binding ElementName=SumPlot}"`). No code-behind
- Mouse zoom and pan: the `WpfPlot` defaults
- Axis labels are set in XAML through `Behaviors/ChartAxes.XLabel` / `YLabel`, so they show on empty charts too
- Tick labels of all axes use "0.##########" with `CultureInfo.InvariantCulture` (no thousands separators: "4800",
  not "4,800" or "4.800"; the ScottPlot default follows the Windows settings). Not "0.###": time ticks can be
  0.00002 s, and 3 decimals would show "0" or the same label twice

## Key UI rules (details in `documentation/ui-spec.md`)
- Two charts in one window: the sum of up to 4 sine waves on top, its spectrum below
- Charts recalculate when the cursor leaves a changed field, and when a signal is added or removed;
  switching the phase unit does not recalculate
- The calculation runs in the background; fields are disabled and it can be cancelled.
  After a cancel both charts are cleared
- The phase field shows the value as entered; a hint shows the normalized angle (3 decimals) when it differs
- The session (parameters only, JSON) is stored in `%AppData%\RubyGraphCalculator\data`,
  never in the program folder

## Logging (Serilog)
- Configured once at application startup (`App.xaml.cs`).
- Output: to a file in `%AppData%\RubyGraphCalculator\logs` and to the debug window.
  Never write logs to the program folder: it can be read-only (for example under `C:\Program Files`)
- The log file rolls daily; only the last 7 files are kept
- Levels: Information and above to the file, Debug and above to the debug window
- The dependency is injected as `Serilog.ILogger` so it can be mocked in tests.
- Exceptions from `RubyGraphCalculator.Core` are caught in `RubyGraphCalculator.UI` and logged.

## Folder structure
- Folders by MVVM role: `Views/`, `ViewModels/`, `Commands/`, `Behaviors/`, `Services/`
  (`Services/`: session storage and other work with files)
  New code goes into the matching folder; ask before creating a new top-level folder
- Namespace matches the folder: `RubyGraphCalculator.UI.Views`
- `App.xaml` stays in the project root. It has no `StartupUri`: `App.OnStartup` is the composition root.
  It configures Serilog, then creates `SignalAnalysisService`, `MainViewModel(service, logger)` and
  `MainWindow` with `DataContext` set to the `MainViewModel`, and shows the window. No DI container
