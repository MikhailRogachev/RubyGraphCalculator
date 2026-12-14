<!--
TEMPLATE: documentation index → README.md in the project root. Written LAST, after
the other documents exist. Fill every {placeholder} from the code and config. Keep it
short: it routes readers to the documents, it doesn't replace them.
All links are relative to the project root, so they start with documentation/.
-->
# RubyGraphCalculator documentation

{One or two sentences: a simulator for learning trigonometric functions and spectra:
build a sum of up to {MaxComponents} sine waves and see its spectrum.}

![{Main window}](documentation/img/main-window-example.png)

## For users

- [User guide](documentation/user-guide.md): how to use the simulator

## For developers

- [Architecture](documentation/architecture.md): how the parts fit together and why
- [Reference](documentation/reference/): Core math and UI types
- [How-to guides](documentation/howto/): build, test, extend
- [UI specification](documentation/ui-spec.md): the design the UI follows

## Quick start

Requirements: {.NET SDK from global.json}, {Windows version from the UI TargetFramework}.

```powershell
dotnet build
dotnet test
dotnet run --project RubyGraphCalculator.UI
```

## Projects

| Project | Purpose |
|---|---|
| `RubyGraphCalculator.Core` | {one line} |
| `RubyGraphCalculator.UI` | {one line} |
| `RubyGraphCalculator.Core.Tests` | {one line} |
| `RubyGraphCalculator.UI.Tests` | {one line} |

## Status and limitations

{Known limitations, TODOs from the report. Omit if none.}
