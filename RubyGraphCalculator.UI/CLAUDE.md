# RubyGraphCalculator.UI
- Detailed UI behaviour (layout, phase display, validation, calculation, session): see `docs/ui-spec.md`.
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
  "Enter a number"; the sample rate must be a whole number
- An empty field counts as 0: the field then shows "0", and the value goes to step 2
  (so an empty phase field becomes 0°, which is allowed)
- Range errors (step 2): the UI writes the message from the data returned by `SignalValidator`,
  for example "Frequency must be between 40 and 30000 Hz"

## MVVM
- No third-party MVVM libraries. `INotifyPropertyChanged` is implemented manually.
- All ViewModels inherit from `ViewModelBase` (`SetProperty` + `[CallerMemberName]`).
- Commands — only via custom `RelayCommand`. Do not create new `ICommand` implementations.
- ViewModel does not access the View and does not reference `ScottPlot` types.
  Data for charts is provided as `double[]` / `double[,]`.

## Charts (ScottPlot)
- Charts are updated only via attached behaviors (`Behaviors/` folder).
  Code-behind is not used for charts.
- Use ScottPlot 5 (the latest stable 5.x when installing) and only the ScottPlot 5 API.
  ScottPlot 4 has a different API (for example `plot.AddSignal(...)` in 4 vs `plot.Add.Signal(...)` in 5):
  never follow ScottPlot 4 examples
- Signals can have millions of points: use the Signal plot type (made for evenly spaced data), not Scatter

## Key UI rules (details in `docs/ui-spec.md`)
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
- `App.xaml` stays in the project root; its `StartupUri` points to `Views/MainWindow.xaml`
