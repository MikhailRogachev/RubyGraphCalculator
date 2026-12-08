# RubyGraphCalculator.UI.Tests — ViewModel tests
- Allowed packages: NUnit, NUnit3TestAdapter, Microsoft.NET.Test.Sdk, Moq. Other packages — only on request
- One test class per ViewModel: `MainViewModel` → `MainViewModelTests`
- Use Assert.That(...) only, not ClassicAssert
- Test ViewModels and `Services`, not WPF windows (no UI automation). Services that work with files are tested
  with real files in a new temporary folder per test (deleted in TearDown), never in %AppData%
- Mock interfaces with Moq (Core interfaces and UI `Services` interfaces), never concrete classes
- Logging is checked with a real Serilog logger and a test sink (`LoggerConfiguration().WriteTo.Sink(sink)`,
  the sink is an `ILogEventSink` that collects `LogEvent`s), not with Moq: `ILogger` has dozens of overloads,
  and a Moq setup would tie the test to the one overload the code happens to call

- Folder structure mirrors `RubyGraphCalculator.UI`: tests for `ViewModels/MainViewModel.cs` go to `ViewModels/MainViewModelTests.cs`,
  namespace `RubyGraphCalculator.UI.Tests.ViewModels`
