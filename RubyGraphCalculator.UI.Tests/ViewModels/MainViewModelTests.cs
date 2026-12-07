using Moq;
using RubyGraphCalculator.Core.Angles;
using RubyGraphCalculator.Core.Contracts;
using RubyGraphCalculator.Core.Signals;
using RubyGraphCalculator.Core.Spectrum;
using RubyGraphCalculator.UI.Commands;
using RubyGraphCalculator.UI.ViewModels;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace RubyGraphCalculator.UI.Tests.ViewModels;

// The service is mocked with Moq. The logger is a real Serilog logger with a collecting sink (see CLAUDE.md).
// A TaskCompletionSource keeps a calculation pending. Without a SynchronizationContext, its SetResult /
// SetException / SetCanceled runs the ViewModel's continuation at once, so the tests check the state right after.
[TestFixture]
public sealed class MainViewModelTests
{
    private const string Ready = "Ready";
    private const string Calculating = "Calculating…";
    private const string CalculationFailed = "Calculation failed";

    private Mock<ISignalAnalysisService> _service = null!;
    private List<AnalyzeCall> _calls = null!;
    private Func<Task<SignalAnalysis>> _nextResult = null!;
    private CollectingSink _sink = null!;
    private Logger _logger = null!;

    /// <summary>The arguments of one AnalyzeAsync call.</summary>
    private sealed record AnalyzeCall(
        IReadOnlyList<SineComponent> Components, int SampleRate, double Duration, CancellationToken Token);

    /// <summary>Collects the log events written to it.</summary>
    private sealed class CollectingSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = [];

        public void Emit(LogEvent logEvent) => Events.Add(logEvent);
    }

    /// <summary>Counts how many times CanExecuteChanged is raised.</summary>
    private sealed class CanExecuteChangedCounter
    {
        public CanExecuteChangedCounter(RelayCommand command)
        {
            command.CanExecuteChanged += (_, _) => Count++;
        }

        public int Count { get; private set; }
    }

    [SetUp]
    public void SetUp()
    {
        _calls = [];
        _nextResult = () => Task.FromResult(CreateAnalysis());

        _service = new Mock<ISignalAnalysisService>();
        _service
            .Setup(s => s.AnalyzeAsync(
                It.IsAny<IReadOnlyList<SineComponent>>(),
                It.IsAny<int>(),
                It.IsAny<double>(),
                It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyList<SineComponent>, int, double, CancellationToken>(
                (components, sampleRate, duration, token) =>
                    _calls.Add(new AnalyzeCall(components, sampleRate, duration, token)))
            .Returns(() => _nextResult());

        _sink = new CollectingSink();
        _logger = new LoggerConfiguration().MinimumLevel.Verbose().WriteTo.Sink(_sink).CreateLogger();
    }

    [TearDown]
    public void TearDown() => _logger.Dispose();

    // ===== Helpers =====

    private MainViewModel CreateViewModel() => new(_service.Object, _logger);

    private static SignalAnalysis CreateAnalysis() =>
        new(
            new Signal([0.0, 0.0001, 0.0002], [0.0, 0.5, 1.0]),
            new AmplitudeSpectrum([0.0, 2500.0, 5000.0], [0.1, 0.2, 0.3], 5000.0));

    private static SignalViewModel AddCard(MainViewModel viewModel)
    {
        viewModel.AddSignalCommand.Execute(null);
        return viewModel.Signals[^1];
    }

    private static List<string> ErrorsOf(MainViewModel viewModel, string propertyName) =>
        viewModel.GetErrors(propertyName).Cast<string>().ToList();

    /// <summary>Makes the next service call return a task that stays pending until the test completes it.</summary>
    private TaskCompletionSource<SignalAnalysis> PendNextCalculation()
    {
        var pending = new TaskCompletionSource<SignalAnalysis>();
        _nextResult = () => pending.Task;
        return pending;
    }

    private IEnumerable<LogEvent> EventsAt(LogEventLevel level) => _sink.Events.Where(e => e.Level == level);

    // ===== Defaults =====

    [Test]
    public void NewViewModel_HasDefaults()
    {
        var viewModel = CreateViewModel();

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.Signals, Is.Empty);
            Assert.That(viewModel.SampleRateText, Is.EqualTo("10000"));
            Assert.That(viewModel.DurationText, Is.EqualTo("1"));
            Assert.That(viewModel.Charts, Is.Null);
            Assert.That(viewModel.IsCalculating, Is.False);
            Assert.That(viewModel.StatusText, Is.EqualTo(Ready));
            Assert.That(viewModel.HasErrors, Is.False);
            Assert.That(viewModel.AddSignalCommand.CanExecute(null), Is.True);
            Assert.That(viewModel.CancelCalculationCommand.CanExecute(null), Is.False);
        });
    }

    [Test]
    public void NewViewModel_DoesNotCallService()
    {
        _ = CreateViewModel();

        Assert.That(_calls, Is.Empty);
    }

    [Test]
    public void Constructor_NullService_ThrowsArgumentNullException()
    {
        Assert.That(() => new MainViewModel(null!, _logger), Throws.ArgumentNullException);
    }

    [Test]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        Assert.That(() => new MainViewModel(_service.Object, null!), Throws.ArgumentNullException);
    }

    // ===== Add =====

    [Test]
    public void AddSignal_AddsCardNumberOne()
    {
        var viewModel = CreateViewModel();

        var card = AddCard(viewModel);

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.Signals, Has.Count.EqualTo(1));
            Assert.That(card.Number, Is.EqualTo(1));
            Assert.That(card.Title, Is.EqualTo("Signal 1"));
        });
    }

    [Test]
    public void AddSignal_CallsServiceOnceWithDefaultCard()
    {
        var viewModel = CreateViewModel();

        AddCard(viewModel);

        Assert.That(_calls, Has.Count.EqualTo(1));
        var call = _calls[0];
        Assert.Multiple(() =>
        {
            Assert.That(call.Components, Has.Count.EqualTo(1));
            Assert.That(call.Components[0].Frequency, Is.EqualTo(440.0));
            Assert.That(call.Components[0].Amplitude, Is.EqualTo(1.0));
            Assert.That(call.Components[0].Phase.Degrees, Is.EqualTo(0.0));
            Assert.That(call.SampleRate, Is.EqualTo(10000));
            Assert.That(call.Duration, Is.EqualTo(1.0));
        });
    }

    [Test]
    public void AddSignal_NumbersCardsInOrder()
    {
        var viewModel = CreateViewModel();

        AddCard(viewModel);
        AddCard(viewModel);
        AddCard(viewModel);

        Assert.That(viewModel.Signals.Select(c => c.Number), Is.EqualTo(new[] { 1, 2, 3 }));
    }

    [Test]
    public void AddSignal_ThreeCards_StillEnabled()
    {
        var viewModel = CreateViewModel();

        AddCard(viewModel);
        AddCard(viewModel);
        AddCard(viewModel);

        Assert.That(viewModel.AddSignalCommand.CanExecute(null), Is.True);
    }

    [Test]
    public void AddSignal_FourCards_Disabled()
    {
        var viewModel = CreateViewModel();

        AddCard(viewModel);
        AddCard(viewModel);
        AddCard(viewModel);
        AddCard(viewModel);

        Assert.That(viewModel.AddSignalCommand.CanExecute(null), Is.False);
    }

    [Test]
    public void AddSignal_FourthCard_RaisesCanExecuteChanged()
    {
        var viewModel = CreateViewModel();
        AddCard(viewModel);
        AddCard(viewModel);
        AddCard(viewModel);
        var counter = new CanExecuteChangedCounter(viewModel.AddSignalCommand);

        AddCard(viewModel);

        Assert.That(counter.Count, Is.GreaterThan(0));
    }

    // ===== Remove =====

    [Test]
    public void RemoveSignal_RenumbersCardsWithoutGaps()
    {
        var viewModel = CreateViewModel();
        var first = AddCard(viewModel);
        var second = AddCard(viewModel);
        var third = AddCard(viewModel);

        second.RemoveCommand.Execute(null);

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.Signals, Is.EqualTo(new[] { first, third }));
            Assert.That(first.Number, Is.EqualTo(1));
            Assert.That(third.Number, Is.EqualTo(2));
            Assert.That(third.Title, Is.EqualTo("Signal 2"));
        });
    }

    [Test]
    public void RemoveSignal_FromFourCards_EnablesAddSignal()
    {
        var viewModel = CreateViewModel();
        AddCard(viewModel);
        AddCard(viewModel);
        AddCard(viewModel);
        var last = AddCard(viewModel);

        last.RemoveCommand.Execute(null);

        Assert.That(viewModel.AddSignalCommand.CanExecute(null), Is.True);
    }

    [Test]
    public void RemoveSignal_CardsLeft_CalculatesRemainingCards()
    {
        var viewModel = CreateViewModel();
        var first = AddCard(viewModel);
        var second = AddCard(viewModel);
        second.FrequencyText = "1000";

        first.RemoveCommand.Execute(null);

        Assert.That(_calls, Has.Count.EqualTo(4));
        Assert.That(_calls[^1].Components.Select(c => c.Frequency), Is.EqualTo(new[] { 1000.0 }));
    }

    [Test]
    public void RemoveSignal_LastCard_ClearsChartsWithoutCallingService()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        Assert.That(viewModel.Charts, Is.Not.Null, "precondition");

        card.RemoveCommand.Execute(null);

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.Signals, Is.Empty);
            Assert.That(viewModel.Charts, Is.Null);
            Assert.That(_calls, Has.Count.EqualTo(1));
            Assert.That(viewModel.StatusText, Is.EqualTo(Ready));
        });
    }

    // ===== What starts a calculation =====

    [Test]
    public void CardValueCommitted_StartsCalculation()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);

        card.FrequencyText = "1000";

        Assert.That(_calls, Has.Count.EqualTo(2));
        Assert.That(_calls[1].Components[0].Frequency, Is.EqualTo(1000.0));
    }

    [Test]
    public void CardPhaseUnitSwitch_DoesNotStartCalculation()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);

        card.IsPhaseInRadians = true;

        Assert.That(_calls, Has.Count.EqualTo(1));
    }

    [Test]
    public void SampleRateText_ValidChange_StartsCalculation()
    {
        var viewModel = CreateViewModel();
        AddCard(viewModel);

        viewModel.SampleRateText = "44100";

        Assert.That(_calls, Has.Count.EqualTo(2));
        Assert.That(_calls[1].SampleRate, Is.EqualTo(44100));
    }

    [Test]
    public void DurationText_ValidChange_StartsCalculation()
    {
        var viewModel = CreateViewModel();
        AddCard(viewModel);

        viewModel.DurationText = "2.5";

        Assert.That(_calls, Has.Count.EqualTo(2));
        Assert.That(_calls[1].Duration, Is.EqualTo(2.5));
    }

    [Test]
    public void SampleRateText_SameValue_DoesNotStartCalculation()
    {
        var viewModel = CreateViewModel();
        AddCard(viewModel);

        viewModel.SampleRateText = "10000";

        Assert.That(_calls, Has.Count.EqualTo(1));
    }

    [Test]
    public void DurationText_SameValueDifferentText_DoesNotStartCalculation()
    {
        var viewModel = CreateViewModel();
        AddCard(viewModel);

        viewModel.DurationText = "1.0";

        Assert.That(_calls, Has.Count.EqualTo(1));
    }

    [Test]
    public void CommonFieldChange_NoCards_DoesNotCallService()
    {
        var viewModel = CreateViewModel();

        viewModel.SampleRateText = "44100";
        viewModel.DurationText = "2.5";

        Assert.Multiple(() =>
        {
            Assert.That(_calls, Is.Empty);
            Assert.That(viewModel.Charts, Is.Null);
        });
    }

    // ===== Common field errors =====

    [TestCase("44100.5", "Enter a whole number")]
    [TestCase("1e4", "Enter a whole number")]
    [TestCase("10000,5", "Use a dot as the decimal separator")]
    [TestCase("999", "Sample rate must be between 1000 and 192000 Hz")]
    [TestCase("192001", "Sample rate must be between 1000 and 192000 Hz")]
    public void SampleRateText_Invalid_ShowsErrorAndDoesNotCalculate(string text, string expectedError)
    {
        var viewModel = CreateViewModel();
        AddCard(viewModel);

        viewModel.SampleRateText = text;

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.SampleRateText, Is.EqualTo(text));
            Assert.That(ErrorsOf(viewModel, nameof(MainViewModel.SampleRateText)), Is.EqualTo(new[] { expectedError }));
            Assert.That(_calls, Has.Count.EqualTo(1));
        });
    }

    [TestCase("0", "Duration must be between 0.1 and 20 s")]
    [TestCase("20.5", "Duration must be between 0.1 and 20 s")]
    [TestCase("abc", "Enter a number")]
    [TestCase("1,5", "Use a dot as the decimal separator")]
    public void DurationText_Invalid_ShowsErrorAndDoesNotCalculate(string text, string expectedError)
    {
        var viewModel = CreateViewModel();
        AddCard(viewModel);

        viewModel.DurationText = text;

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.DurationText, Is.EqualTo(text));
            Assert.That(ErrorsOf(viewModel, nameof(MainViewModel.DurationText)), Is.EqualTo(new[] { expectedError }));
            Assert.That(_calls, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public void SampleRateText_InvalidThenValid_ClearsErrorAndCalculates()
    {
        var viewModel = CreateViewModel();
        AddCard(viewModel);
        viewModel.SampleRateText = "999";

        viewModel.SampleRateText = "44100";

        Assert.Multiple(() =>
        {
            Assert.That(ErrorsOf(viewModel, nameof(MainViewModel.SampleRateText)), Is.Empty);
            Assert.That(_calls, Has.Count.EqualTo(2));
            Assert.That(_calls[1].SampleRate, Is.EqualTo(44100));
        });
    }

    // ===== An error in any field blocks the calculation =====

    [Test]
    public void CardError_BlocksCalculationFromAnotherCard()
    {
        var viewModel = CreateViewModel();
        var first = AddCard(viewModel);
        var second = AddCard(viewModel);
        var charts = viewModel.Charts;
        first.FrequencyText = "abc";

        second.FrequencyText = "1000";

        Assert.Multiple(() =>
        {
            Assert.That(_calls, Has.Count.EqualTo(2));
            Assert.That(viewModel.Charts, Is.SameAs(charts), "the charts keep the last valid result");
        });
    }

    [Test]
    public void CardError_BlocksCalculationFromCommonField()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        card.AmplitudeText = "10";

        viewModel.SampleRateText = "44100";
        viewModel.DurationText = "2.5";

        Assert.That(_calls, Has.Count.EqualTo(1));
    }

    [Test]
    public void CardError_BlocksCalculationFromAddedCard()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        card.FrequencyText = "abc";

        AddCard(viewModel);

        Assert.That(_calls, Has.Count.EqualTo(1));
    }

    [Test]
    public void CardError_BlocksCalculationFromRemovingAnotherCard()
    {
        var viewModel = CreateViewModel();
        var invalid = AddCard(viewModel);
        var other = AddCard(viewModel);
        invalid.FrequencyText = "abc";

        other.RemoveCommand.Execute(null);

        Assert.That(_calls, Has.Count.EqualTo(2));
    }

    [Test]
    public void RemovingTheInvalidCard_StartsCalculation()
    {
        var viewModel = CreateViewModel();
        var valid = AddCard(viewModel);
        var invalid = AddCard(viewModel);
        valid.FrequencyText = "1000";
        invalid.FrequencyText = "abc";

        invalid.RemoveCommand.Execute(null);

        Assert.That(_calls, Has.Count.EqualTo(4));
        Assert.That(_calls[^1].Components.Select(c => c.Frequency), Is.EqualTo(new[] { 1000.0 }));
    }

    [Test]
    public void SampleRateError_BlocksCalculationFromCard()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        viewModel.SampleRateText = "999";

        card.FrequencyText = "1000";

        Assert.That(_calls, Has.Count.EqualTo(1));
    }

    [Test]
    public void DurationError_BlocksCalculationFromSampleRate()
    {
        var viewModel = CreateViewModel();
        AddCard(viewModel);
        viewModel.DurationText = "abc";

        viewModel.SampleRateText = "44100";

        Assert.That(_calls, Has.Count.EqualTo(1));
    }

    [Test]
    public void SampleRateError_BlocksCalculationFromAddedCard()
    {
        var viewModel = CreateViewModel();
        AddCard(viewModel);
        viewModel.SampleRateText = "1e4";

        AddCard(viewModel);

        Assert.That(_calls, Has.Count.EqualTo(1));
    }

    // ===== Snapshot =====

    [Test]
    public void Calculation_GetsNewArrayEachTime()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);

        card.FrequencyText = "1000";

        Assert.Multiple(() =>
        {
            Assert.That(_calls[0].Components, Is.TypeOf<SineComponent[]>());
            Assert.That(_calls[1].Components, Is.TypeOf<SineComponent[]>());
            Assert.That(_calls[1].Components, Is.Not.SameAs(_calls[0].Components));
        });
    }

    [Test]
    public void Calculation_ComponentsDoNotChangeWhenCardIsRemovedLater()
    {
        var viewModel = CreateViewModel();
        var first = AddCard(viewModel);
        var second = AddCard(viewModel);
        second.FrequencyText = "1000";
        var snapshot = _calls[^1].Components;

        first.RemoveCommand.Execute(null);

        Assert.Multiple(() =>
        {
            Assert.That(snapshot, Has.Count.EqualTo(2));
            Assert.That(snapshot.Select(c => c.Frequency), Is.EqualTo(new[] { 440.0, 1000.0 }));
        });
    }

    [Test]
    public void Calculation_ComponentsDoNotChangeWhenCardIsEditedLater()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        var snapshot = _calls[0].Components;

        card.FrequencyText = "1000";

        Assert.That(snapshot[0].Frequency, Is.EqualTo(440.0));
    }

    // ===== While calculating =====

    [Test]
    public void WhileCalculating_StateShowsCalculation()
    {
        var viewModel = CreateViewModel();
        var first = AddCard(viewModel);
        var second = AddCard(viewModel);
        PendNextCalculation();

        first.FrequencyText = "1000";

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.IsCalculating, Is.True);
            Assert.That(viewModel.StatusText, Is.EqualTo(Calculating));
            Assert.That(viewModel.AddSignalCommand.CanExecute(null), Is.False);
            Assert.That(first.RemoveCommand.CanExecute(null), Is.False);
            Assert.That(second.RemoveCommand.CanExecute(null), Is.False);
            Assert.That(viewModel.CancelCalculationCommand.CanExecute(null), Is.True);
        });
    }

    [Test]
    public void WhileCalculating_AddedCardIsDisabledToo()
    {
        var viewModel = CreateViewModel();
        PendNextCalculation();

        var card = AddCard(viewModel);

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.IsCalculating, Is.True);
            Assert.That(card.RemoveCommand.CanExecute(null), Is.False);
            Assert.That(viewModel.AddSignalCommand.CanExecute(null), Is.False);
        });
    }

    [Test]
    public void CalculationStart_RaisesCanExecuteChanged()
    {
        var viewModel = CreateViewModel();
        var first = AddCard(viewModel);
        var second = AddCard(viewModel);
        var add = new CanExecuteChangedCounter(viewModel.AddSignalCommand);
        var cancel = new CanExecuteChangedCounter(viewModel.CancelCalculationCommand);
        var removeFirst = new CanExecuteChangedCounter(first.RemoveCommand);
        var removeSecond = new CanExecuteChangedCounter(second.RemoveCommand);
        PendNextCalculation();

        first.FrequencyText = "1000";

        Assert.Multiple(() =>
        {
            Assert.That(add.Count, Is.GreaterThan(0));
            Assert.That(cancel.Count, Is.GreaterThan(0));
            Assert.That(removeFirst.Count, Is.GreaterThan(0));
            Assert.That(removeSecond.Count, Is.GreaterThan(0));
        });
    }

    [Test]
    public void CalculationEnd_RaisesCanExecuteChanged()
    {
        var viewModel = CreateViewModel();
        var first = AddCard(viewModel);
        var second = AddCard(viewModel);
        var pending = PendNextCalculation();
        first.FrequencyText = "1000";
        var add = new CanExecuteChangedCounter(viewModel.AddSignalCommand);
        var cancel = new CanExecuteChangedCounter(viewModel.CancelCalculationCommand);
        var removeFirst = new CanExecuteChangedCounter(first.RemoveCommand);
        var removeSecond = new CanExecuteChangedCounter(second.RemoveCommand);

        pending.SetResult(CreateAnalysis());

        Assert.Multiple(() =>
        {
            Assert.That(add.Count, Is.GreaterThan(0));
            Assert.That(cancel.Count, Is.GreaterThan(0));
            Assert.That(removeFirst.Count, Is.GreaterThan(0));
            Assert.That(removeSecond.Count, Is.GreaterThan(0));
        });
    }

    [Test]
    public void CalculationEnd_EnablesCommandsAgain()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        var pending = PendNextCalculation();
        card.FrequencyText = "1000";

        pending.SetResult(CreateAnalysis());

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.IsCalculating, Is.False);
            Assert.That(viewModel.AddSignalCommand.CanExecute(null), Is.True);
            Assert.That(card.RemoveCommand.CanExecute(null), Is.True);
            Assert.That(viewModel.CancelCalculationCommand.CanExecute(null), Is.False);
        });
    }

    // ===== Completion =====

    [Test]
    public void CalculationCompleted_ChartsHoldResult()
    {
        var viewModel = CreateViewModel();
        var first = AddCard(viewModel);
        var second = AddCard(viewModel);
        second.AmplitudeText = "2.5";
        var pending = PendNextCalculation();
        viewModel.SampleRateText = "44100";
        var analysis = CreateAnalysis();

        pending.SetResult(analysis);

        var charts = viewModel.Charts;
        Assert.That(charts, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(charts!.SumValues, Is.SameAs(analysis.Signal.Values));
            Assert.That(charts.SampleRate, Is.EqualTo(44100.0));
            Assert.That(charts.SumLimit, Is.EqualTo(3.5));
            Assert.That(charts.SpectrumFrequencies, Is.SameAs(analysis.Spectrum.Frequencies));
            Assert.That(charts.SpectrumAmplitudes, Is.SameAs(analysis.Spectrum.Amplitudes));
            Assert.That(viewModel.StatusText, Is.EqualTo(Ready));
            Assert.That(viewModel.IsCalculating, Is.False);
        });
    }

    [Test]
    public void CalculationCompleted_RaisesPropertyChangedForCharts()
    {
        var viewModel = CreateViewModel();
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        AddCard(viewModel);

        Assert.That(changed, Does.Contain(nameof(MainViewModel.Charts)));
    }

    // ===== Cancel =====

    [Test]
    public void CancelCalculation_CancelsTokenGivenToService()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        PendNextCalculation();
        card.FrequencyText = "1000";
        var token = _calls[^1].Token;
        Assert.That(token.IsCancellationRequested, Is.False, "precondition");

        viewModel.CancelCalculationCommand.Execute(null);

        Assert.That(token.IsCancellationRequested, Is.True);
    }

    [Test]
    public void CancelledCalculation_ClearsChartsAndLogsDebug()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        Assert.That(viewModel.Charts, Is.Not.Null, "precondition");
        var pending = PendNextCalculation();
        card.FrequencyText = "1000";
        var token = _calls[^1].Token;
        viewModel.CancelCalculationCommand.Execute(null);

        pending.SetCanceled(token);

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.Charts, Is.Null);
            Assert.That(viewModel.StatusText, Is.EqualTo(Ready));
            Assert.That(viewModel.IsCalculating, Is.False);
            Assert.That(EventsAt(LogEventLevel.Debug), Is.Not.Empty);
            Assert.That(EventsAt(LogEventLevel.Error), Is.Empty);
        });
    }

    [Test]
    public void CancelledCalculation_OperationCanceledException_ClearsCharts()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        var pending = PendNextCalculation();
        card.FrequencyText = "1000";
        var token = _calls[^1].Token;
        viewModel.CancelCalculationCommand.Execute(null);

        pending.SetException(new OperationCanceledException(token));

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.Charts, Is.Null);
            Assert.That(viewModel.StatusText, Is.EqualTo(Ready));
            Assert.That(EventsAt(LogEventLevel.Debug), Is.Not.Empty);
        });
    }

    // ===== Failure =====

    [Test]
    public void FailedCalculation_ClearsChartsAndLogsError()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        Assert.That(viewModel.Charts, Is.Not.Null, "precondition");
        var pending = PendNextCalculation();
        card.FrequencyText = "1000";
        var exception = new InvalidOperationException("Test failure");

        Assert.That(() => pending.SetException(exception), Throws.Nothing);

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.Charts, Is.Null);
            Assert.That(viewModel.StatusText, Is.EqualTo(CalculationFailed));
            Assert.That(viewModel.IsCalculating, Is.False);
            Assert.That(EventsAt(LogEventLevel.Error).Select(e => e.Exception), Is.EqualTo(new[] { exception }));
        });
    }

    [Test]
    public void ServiceThrowsSynchronously_HandledLikeFailedTask()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        Assert.That(viewModel.Charts, Is.Not.Null, "precondition");
        var exception = new InvalidOperationException("Test failure");
        _nextResult = () => throw exception;

        Assert.That(() => card.FrequencyText = "1000", Throws.Nothing);

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.Charts, Is.Null);
            Assert.That(viewModel.StatusText, Is.EqualTo(CalculationFailed));
            Assert.That(viewModel.IsCalculating, Is.False);
            Assert.That(viewModel.AddSignalCommand.CanExecute(null), Is.True);
            Assert.That(EventsAt(LogEventLevel.Error).Select(e => e.Exception), Is.EqualTo(new[] { exception }));
        });
    }

    [Test]
    public void FailedCalculation_StatusChangesWhenNextCalculationStarts()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        _nextResult = () => Task.FromException<SignalAnalysis>(new InvalidOperationException("Test failure"));
        card.FrequencyText = "1000";
        Assert.That(viewModel.StatusText, Is.EqualTo(CalculationFailed), "precondition");
        var pending = PendNextCalculation();

        card.FrequencyText = "2000";
        var whileRunning = viewModel.StatusText;
        pending.SetResult(CreateAnalysis());

        Assert.Multiple(() =>
        {
            Assert.That(whileRunning, Is.EqualTo(Calculating));
            Assert.That(viewModel.StatusText, Is.EqualTo(Ready));
            Assert.That(viewModel.Charts, Is.Not.Null);
        });
    }

    // ===== Change notification =====

    [Test]
    public void CalculationStart_RaisesPropertyChangedForIsCalculatingAndStatusText()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        PendNextCalculation();
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        card.FrequencyText = "1000";

        Assert.Multiple(() =>
        {
            Assert.That(changed, Does.Contain(nameof(MainViewModel.IsCalculating)));
            Assert.That(changed, Does.Contain(nameof(MainViewModel.StatusText)));
        });
    }

    [Test]
    public void CalculationEnd_RaisesPropertyChangedForIsCalculatingAndStatusText()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        var pending = PendNextCalculation();
        card.FrequencyText = "1000";
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        pending.SetResult(CreateAnalysis());

        Assert.Multiple(() =>
        {
            Assert.That(changed, Does.Contain(nameof(MainViewModel.IsCalculating)));
            Assert.That(changed, Does.Contain(nameof(MainViewModel.StatusText)));
        });
    }

    [Test]
    public void RemoveSignal_LastCard_RaisesPropertyChangedForCharts()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        card.RemoveCommand.Execute(null);

        Assert.That(changed, Does.Contain(nameof(MainViewModel.Charts)));
    }

    // ===== Empty common fields count as 0 =====

    [Test]
    public void SampleRateText_Empty_BecomesZeroWithRangeError()
    {
        var viewModel = CreateViewModel();
        AddCard(viewModel);

        viewModel.SampleRateText = string.Empty;

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.SampleRateText, Is.EqualTo("0"));
            Assert.That(
                ErrorsOf(viewModel, nameof(MainViewModel.SampleRateText)),
                Is.EqualTo(new[] { "Sample rate must be between 1000 and 192000 Hz" }));
            Assert.That(_calls, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public void DurationText_Empty_BecomesZeroWithRangeError()
    {
        var viewModel = CreateViewModel();
        AddCard(viewModel);

        viewModel.DurationText = string.Empty;

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.DurationText, Is.EqualTo("0"));
            Assert.That(
                ErrorsOf(viewModel, nameof(MainViewModel.DurationText)),
                Is.EqualTo(new[] { "Duration must be between 0.1 and 20 s" }));
            Assert.That(_calls, Has.Count.EqualTo(1));
        });
    }
}
