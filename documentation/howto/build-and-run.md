# How to build and run the simulator

**Goal:** the RubyGraphCalculator window running from source.
**Prerequisites:**

- Windows 10 version 2004 (build 19041) or later: the UI targets
  `net10.0-windows10.0.19041.0`.
- The .NET SDK named in `global.json`: version `11.0.100`, `rollForward: latestFeature`
  (a later feature band of 11.0 also works).
- The repository cloned locally. Run all commands from the repository root.

## Steps

1. Restore and build all four projects:

   ```powershell
   dotnet build
   ```

2. Start the application:

   ```powershell
   dotnet run --project RubyGraphCalculator.UI
   ```

3. Optional: build the way CI does (Release, warnings as errors):

   ```powershell
   dotnet build --configuration Release -warnaserror
   ```

## Check the result

- The window "RubyGraphCalculator" opens (1280 × 800, minimum 1024 × 768).
- On the very first start there are no signals and both charts are empty; the status bar shows
  "Ready". With a saved session the signals are restored and the charts are drawn at once.
- The application creates `%AppData%\RubyGraphCalculator\logs` (log files) and, after the first
  save, `%AppData%\RubyGraphCalculator\data\session.json`.

## Where the application keeps its files

| Folder | Content |
|---|---|
| `%AppData%\RubyGraphCalculator\data` | `session.json`, the saved session |
| `%AppData%\RubyGraphCalculator\logs` | `log-<yyyyMMdd>.txt`, one per day, last 7 kept |

Nothing is written to the program folder.

## Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| The build says the SDK in `global.json` was not found | An older .NET SDK is installed | Install .NET SDK 11.0.100 or a later 11.0 feature band |
| "The saved session could not be loaded: …" on start | `session.json` is damaged or from another version | Click OK (the screen starts clean), or delete `%AppData%\RubyGraphCalculator\data\session.json` |
| The application closes after an error | An unhandled exception | Read the latest file in `%AppData%\RubyGraphCalculator\logs` |

## Related

- [Run the tests and checks](run-tests.md)
- [Architecture](../architecture.md)
