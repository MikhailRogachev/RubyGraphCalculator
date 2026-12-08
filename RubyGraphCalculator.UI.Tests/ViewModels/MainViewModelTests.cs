using Moq;
using RubyGraphCalculator.Core.Angles;
using RubyGraphCalculator.Core.Contracts;
using RubyGraphCalculator.Core.Signals;
using RubyGraphCalculator.Core.Spectrum;
using RubyGraphCalculator.UI.Commands;
using RubyGraphCalculator.UI.Services;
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
    private const string UnsavedChanges = "Unsaved changes";

    private Mock<ISignalAnalysisService> _service = null!;
    private List<AnalyzeCall> _calls = null!;
    private Func<Task<SignalAnalysis>> _nextResult = null!;
    private CollectingSink _sink = null!;
    private Logger _logger = null!;
    private Mock<ISessionStore> _store = null!;
    private Mock<IDialogService> _dialogs = null!;
    private List<SessionData> _saved = null!;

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

        // By default there is no saved session.
        _saved = [];
        _store = new Mock<ISessionStore>();
        _store.Setup(s => s.Load()).Returns(new SessionLoadResult(null, null));
        _store.SetupGet(s => s.Exists).Returns(false);
        _store.Setup(s => s.Save(It.IsAny<SessionData>())).Callback<SessionData>(data => _saved.Add(data));

        _dialogs = new Mock<IDialogService>();
    }

    [TearDown]
    public void TearDown() => _logger.Dispose();

    // ===== Helpers =====

    private MainViewModel CreateViewModel() => new(_service.Object, _logger, _store.Object, _dialogs.Object);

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
        Assert.That(
            () => new MainViewModel(null!, _logger, _store.Object, _dialogs.Object),
            Throws.ArgumentNullException);
    }

    [Test]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        Assert.That(
            () => new MainViewModel(_service.Object, null!, _store.Object, _dialogs.Object),
            Throws.ArgumentNullException);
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

    // ===== Nyquist warnings =====

    private const string Card1At6000 =
        "Signal 1: 6000 Hz is above the Nyquist frequency (5000 Hz). In the spectrum it appears at 4000 Hz (aliasing).";

    [Test]
    public void NewViewModel_NoNyquistWarnings()
    {
        var viewModel = CreateViewModel();

        Assert.That(viewModel.NyquistWarnings, Is.Empty);
    }

    // 5000 Hz is exactly the Nyquist frequency at 10000 Hz: no warning.
    [TestCase("440")]
    [TestCase("4999")]
    public void NyquistWarnings_FrequencyAtOrBelowNyquist_Empty(string frequency)
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);

        card.FrequencyText = frequency;

        Assert.That(viewModel.NyquistWarnings, Is.Empty);
    }

    private const string Card1AtNyquist =
        "Signal 1: 5000 Hz is exactly the Nyquist frequency. Its samples depend on the phase: at 0° they are all zero.";

    [Test]
    public void NyquistWarnings_CardExactlyAtNyquist_ShowsExactMessage()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);

        card.FrequencyText = "5000";

        Assert.That(viewModel.NyquistWarnings, Is.EqualTo(new[] { Card1AtNyquist }));
    }

    [Test]
    public void NyquistWarnings_CardsAtAndAboveNyquist_BothLinesInCardOrder()
    {
        var viewModel = CreateViewModel();
        var first = AddCard(viewModel);
        var second = AddCard(viewModel);

        first.FrequencyText = "5000";
        second.FrequencyText = "6000";

        Assert.That(
            viewModel.NyquistWarnings,
            Is.EqualTo(new[]
            {
                Card1AtNyquist,
                "Signal 2: 6000 Hz is above the Nyquist frequency (5000 Hz). In the spectrum it appears at 4000 Hz (aliasing).",
            }));
    }

    // The order follows the cards, not the kind of warning: above Nyquist on card 1, at Nyquist on card 2.
    [Test]
    public void NyquistWarnings_CardsAboveAndAtNyquist_BothLinesInCardOrder()
    {
        var viewModel = CreateViewModel();
        var first = AddCard(viewModel);
        var second = AddCard(viewModel);

        first.FrequencyText = "6000";
        second.FrequencyText = "5000";

        Assert.That(
            viewModel.NyquistWarnings,
            Is.EqualTo(new[]
            {
                Card1At6000,
                "Signal 2: 5000 Hz is exactly the Nyquist frequency. Its samples depend on the phase: at 0° they are all zero.",
            }));
    }

    [Test]
    public void NyquistWarnings_AtNyquistThenSampleRateChanges_LineDisappears()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        card.FrequencyText = "5000";
        Assert.That(viewModel.NyquistWarnings, Is.EqualTo(new[] { Card1AtNyquist }), "precondition");

        viewModel.SampleRateText = "20000";

        Assert.That(viewModel.NyquistWarnings, Is.Empty);
    }

    [Test]
    public void NyquistWarnings_CardCommitAboveNyquist_ShowsExactMessage()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);

        card.FrequencyText = "6000";

        Assert.That(viewModel.NyquistWarnings, Is.EqualTo(new[] { Card1At6000 }));
    }

    [Test]
    public void NyquistWarnings_SampleRateCommit_ShowsWarning()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        card.FrequencyText = "3000";
        Assert.That(viewModel.NyquistWarnings, Is.Empty, "precondition");

        viewModel.SampleRateText = "5000";

        Assert.That(
            viewModel.NyquistWarnings,
            Is.EqualTo(new[]
            {
                "Signal 1: 3000 Hz is above the Nyquist frequency (2500 Hz). In the spectrum it appears at 2000 Hz (aliasing).",
            }));
    }

    // Warnings follow the card's errors at once (ErrorsChanged), not only the events that start a calculation.

    [Test]
    public void NyquistWarnings_FrequencyBecomesInvalid_DisappearAtOnce()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        card.FrequencyText = "6000";

        card.FrequencyText = "abc";

        Assert.That(viewModel.NyquistWarnings, Is.Empty);
    }

    // Fixing the field to its last valid value raises no ValueCommitted: only ErrorsChanged brings the warning back.
    [Test]
    public void NyquistWarnings_FrequencyFixedToLastValidValue_ComeBackAtOnce()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        card.FrequencyText = "6000";
        card.FrequencyText = "abc";
        var commits = 0;
        card.ValueCommitted += (_, _) => commits++;

        card.FrequencyText = "6000";

        Assert.Multiple(() =>
        {
            Assert.That(commits, Is.EqualTo(0), "precondition: no ValueCommitted");
            Assert.That(viewModel.NyquistWarnings, Is.EqualTo(new[] { Card1At6000 }));
        });
    }

    [Test]
    public void NyquistWarnings_FrequencyFixedToNewValue_ShowNewValue()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        card.FrequencyText = "6000";
        card.FrequencyText = "abc";

        card.FrequencyText = "7000";

        Assert.That(
            viewModel.NyquistWarnings,
            Is.EqualTo(new[]
            {
                "Signal 1: 7000 Hz is above the Nyquist frequency (5000 Hz). In the spectrum it appears at 3000 Hz (aliasing).",
            }));
    }

    [Test]
    public void NyquistWarnings_AmplitudeErrorAndFix_RemoveAndRestoreWarning()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        card.FrequencyText = "6000";

        card.AmplitudeText = "10";
        var withError = viewModel.NyquistWarnings;
        card.AmplitudeText = "1";

        Assert.Multiple(() =>
        {
            Assert.That(withError, Is.Empty);
            Assert.That(viewModel.NyquistWarnings, Is.EqualTo(new[] { Card1At6000 }));
        });
    }

    [Test]
    public void NyquistWarnings_SampleRateGoesUp_Disappear()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        card.FrequencyText = "6000";

        viewModel.SampleRateText = "20000";

        Assert.That(viewModel.NyquistWarnings, Is.Empty);
    }

    [Test]
    public void NyquistWarnings_CardRemoved_Disappear()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        card.FrequencyText = "6000";

        card.RemoveCommand.Execute(null);

        Assert.That(viewModel.NyquistWarnings, Is.Empty);
    }

    [Test]
    public void NyquistWarnings_AfterRemoval_UseNewCardNumbers()
    {
        var viewModel = CreateViewModel();
        var first = AddCard(viewModel);
        AddCard(viewModel);
        var third = AddCard(viewModel);
        third.FrequencyText = "6000";

        first.RemoveCommand.Execute(null);

        Assert.That(
            viewModel.NyquistWarnings,
            Is.EqualTo(new[]
            {
                "Signal 2: 6000 Hz is above the Nyquist frequency (5000 Hz). In the spectrum it appears at 4000 Hz (aliasing).",
            }));
    }

    [Test]
    public void NyquistWarnings_SeveralCards_OneLinePerCardInOrder()
    {
        var viewModel = CreateViewModel();
        var first = AddCard(viewModel);
        AddCard(viewModel);
        var third = AddCard(viewModel);
        first.FrequencyText = "6000";

        third.FrequencyText = "12000";

        Assert.That(
            viewModel.NyquistWarnings,
            Is.EqualTo(new[]
            {
                Card1At6000,
                "Signal 3: 12000 Hz is above the Nyquist frequency (5000 Hz). In the spectrum it appears at 2000 Hz (aliasing).",
            }));
    }

    [Test]
    public void NyquistWarnings_CardWithError_NoWarning()
    {
        var viewModel = CreateViewModel();
        var first = AddCard(viewModel);
        var second = AddCard(viewModel);
        first.FrequencyText = "6000";
        first.FrequencyText = "abc";

        second.FrequencyText = "1000";

        Assert.That(viewModel.NyquistWarnings, Is.Empty);
    }

    // The calculation is blocked by the sample rate error, but the warnings are recomputed
    // with the last valid sample rate (10000 Hz).
    [Test]
    public void NyquistWarnings_InvalidSampleRate_UseLastValidSampleRate()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        card.FrequencyText = "6000";
        viewModel.SampleRateText = "999";

        card.FrequencyText = "7000";

        Assert.Multiple(() =>
        {
            Assert.That(
                viewModel.NyquistWarnings,
                Is.EqualTo(new[]
                {
                    "Signal 1: 7000 Hz is above the Nyquist frequency (5000 Hz). In the spectrum it appears at 3000 Hz (aliasing).",
                }));
            Assert.That(_calls, Has.Count.EqualTo(2), "the calculation is still blocked");
        });
    }

    [Test]
    public void NyquistWarnings_InvalidSampleRate_KeepWarnings()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        card.FrequencyText = "6000";

        viewModel.SampleRateText = "999";

        Assert.That(viewModel.NyquistWarnings, Is.EqualTo(new[] { Card1At6000 }));
    }

    [Test]
    public void NyquistWarnings_ChangeAtOnceWhileCalculationIsPending()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        PendNextCalculation();

        card.FrequencyText = "6000";

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.IsCalculating, Is.True, "precondition");
            Assert.That(viewModel.NyquistWarnings, Is.EqualTo(new[] { Card1At6000 }));
        });
    }

    [Test]
    public void NyquistWarnings_Change_RaisesPropertyChanged()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        card.FrequencyText = "6000";

        Assert.That(changed, Does.Contain(nameof(MainViewModel.NyquistWarnings)));
    }

    [Test]
    public void NyquistWarnings_Recomputed_NewListEachTime()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        card.FrequencyText = "6000";
        var before = viewModel.NyquistWarnings;

        card.FrequencyText = "7000";

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.NyquistWarnings, Is.Not.SameAs(before));
            Assert.That(before, Is.EqualTo(new[] { Card1At6000 }), "the old list is not changed");
        });
    }

    // Numbers use "0.###" with the invariant culture: no trailing zeros, no thousands separators.
    [Test]
    public void NyquistWarnings_OddSampleRate_FormatsNyquistWithoutTrailingZeros()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        card.FrequencyText = "30000";

        viewModel.SampleRateText = "44101";

        Assert.That(
            viewModel.NyquistWarnings,
            Is.EqualTo(new[]
            {
                "Signal 1: 30000 Hz is above the Nyquist frequency (22050.5 Hz). In the spectrum it appears at 14101 Hz (aliasing).",
            }));
    }

    [TestCase(
        "6000.5",
        "Signal 1: 6000.5 Hz is above the Nyquist frequency (5000 Hz). In the spectrum it appears at 3999.5 Hz (aliasing).")]
    [TestCase(
        "6000.25",
        "Signal 1: 6000.25 Hz is above the Nyquist frequency (5000 Hz). In the spectrum it appears at 3999.75 Hz (aliasing).")]
    [TestCase(
        "6000.12345",
        "Signal 1: 6000.123 Hz is above the Nyquist frequency (5000 Hz). In the spectrum it appears at 3999.877 Hz (aliasing).")]
    public void NyquistWarnings_FractionalFrequency_FormatsWithUpToThreeDecimals(string frequency, string expected)
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);

        card.FrequencyText = frequency;

        Assert.That(viewModel.NyquistWarnings, Is.EqualTo(new[] { expected }));
    }

    // ===== Status bar =====

    /// <summary>10000 samples; spectrum step 10000 / 16384 = 0.6103515625 Hz.</summary>
    private static SignalAnalysis CreateStatusBarAnalysis() =>
        new(
            new Signal(new double[10000], new double[10000]),
            new AmplitudeSpectrum([0.0, 0.6103515625, 1.220703125], [0.0, 0.0, 0.0], 5000.0));

    [Test]
    public void StatusBar_NoCharts_Empty()
    {
        var viewModel = CreateViewModel();

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.SampleCountText, Is.EqualTo(string.Empty));
            Assert.That(viewModel.SpectrumStepText, Is.EqualTo(string.Empty));
        });
    }

    [Test]
    public void StatusBar_AfterCalculation_ShowsSampleCountAndSpectrumStep()
    {
        var viewModel = CreateViewModel();
        var pending = PendNextCalculation();
        AddCard(viewModel);

        pending.SetResult(CreateStatusBarAnalysis());

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.SampleCountText, Is.EqualTo("Samples: 10000"));
            Assert.That(viewModel.SpectrumStepText, Is.EqualTo("Spectrum step: 0.61 Hz"));
        });
    }

    [Test]
    public void StatusBar_WholeSpectrumStep_HasNoDecimals()
    {
        var viewModel = CreateViewModel();

        AddCard(viewModel);

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.SampleCountText, Is.EqualTo("Samples: 3"));
            Assert.That(viewModel.SpectrumStepText, Is.EqualTo("Spectrum step: 2500 Hz"));
        });
    }

    [Test]
    public void StatusBar_ChartsClearedByRemovingLastCard_Empty()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        Assert.That(viewModel.SampleCountText, Is.Not.Empty, "precondition");

        card.RemoveCommand.Execute(null);

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.SampleCountText, Is.EqualTo(string.Empty));
            Assert.That(viewModel.SpectrumStepText, Is.EqualTo(string.Empty));
        });
    }

    [Test]
    public void StatusBar_ChartsClearedByCancel_Empty()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        var pending = PendNextCalculation();
        card.FrequencyText = "1000";
        var token = _calls[^1].Token;
        viewModel.CancelCalculationCommand.Execute(null);

        pending.SetCanceled(token);

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.SampleCountText, Is.EqualTo(string.Empty));
            Assert.That(viewModel.SpectrumStepText, Is.EqualTo(string.Empty));
        });
    }

    [Test]
    public void StatusBar_WhileNewCalculationIsPending_KeepsOldValues()
    {
        var viewModel = CreateViewModel();
        var card = AddCard(viewModel);
        PendNextCalculation();

        card.FrequencyText = "1000";

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.IsCalculating, Is.True, "precondition");
            Assert.That(viewModel.SampleCountText, Is.EqualTo("Samples: 3"));
            Assert.That(viewModel.SpectrumStepText, Is.EqualTo("Spectrum step: 2500 Hz"));
        });
    }

    [Test]
    public void StatusBar_ChangesWithCharts_RaisesPropertyChanged()
    {
        var viewModel = CreateViewModel();
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        AddCard(viewModel);

        Assert.Multiple(() =>
        {
            Assert.That(changed, Does.Contain(nameof(MainViewModel.SampleCountText)));
            Assert.That(changed, Does.Contain(nameof(MainViewModel.SpectrumStepText)));
        });
    }

    // ===== Chart data: initial span and peak labels =====

    /// <summary>
    /// A hand-made spectrum with two peaks: 440.0021 Hz (0.6) and the last point 880.004 Hz (0.99812).
    /// The larger one has the higher frequency, so PeakFinder order differs from the order of the points.
    /// </summary>
    private static SignalAnalysis CreatePeakAnalysis() =>
        new(
            new Signal([0.0, 0.0001, 0.0002], [0.0, 0.5, 1.0]),
            new AmplitudeSpectrum(
                [0.0, 220.001, 440.0021, 660.003, 880.004],
                [0.0, 0.05, 0.6, 0.1, 0.99812],
                880.004));

    [Test]
    public void Charts_OneCard_InitialSpanIsFivePeriodsOfItsFrequency()
    {
        var viewModel = CreateViewModel();

        AddCard(viewModel);

        Assert.That(viewModel.Charts!.InitialSpan, Is.EqualTo(5.0 / 440.0).Within(1e-9));
    }

    [Test]
    public void Charts_TwoCards_InitialSpanUsesLowestFrequencyOfSnapshot()
    {
        var viewModel = CreateViewModel();
        AddCard(viewModel);
        var second = AddCard(viewModel);

        second.FrequencyText = "1000";

        Assert.That(viewModel.Charts!.InitialSpan, Is.EqualTo(5.0 / 440.0).Within(1e-9));
    }

    [Test]
    public void Charts_LowestFrequencyChanged_InitialSpanFollows()
    {
        var viewModel = CreateViewModel();
        AddCard(viewModel);
        var second = AddCard(viewModel);

        second.FrequencyText = "250";

        Assert.That(viewModel.Charts!.InitialSpan, Is.EqualTo(0.02).Within(1e-9));
    }

    // 5 / 40 Hz = 0.125 s is longer than the signal: the whole signal is shown.
    [Test]
    public void Charts_SignalShorterThanFivePeriods_InitialSpanIsDuration()
    {
        var viewModel = CreateViewModel();
        viewModel.DurationText = "0.1";
        var card = AddCard(viewModel);

        card.FrequencyText = "40";

        Assert.That(viewModel.Charts!.InitialSpan, Is.EqualTo(0.1).Within(1e-9));
    }

    [Test]
    public void Charts_HandMadeSpectrum_PeakTextsInPeakFinderOrder()
    {
        var viewModel = CreateViewModel();
        _nextResult = () => Task.FromResult(CreatePeakAnalysis());

        AddCard(viewModel);

        Assert.That(
            viewModel.Charts!.Peaks.Select(peak => peak.Text),
            Is.EqualTo(new[] { "880.004 Hz · 0.998", "440.002 Hz · 0.6" }));
    }

    // The label is placed at the exact point, only the text is rounded.
    [Test]
    public void Charts_HandMadeSpectrum_PeakPositionsAreExactValues()
    {
        var viewModel = CreateViewModel();
        _nextResult = () => Task.FromResult(CreatePeakAnalysis());

        AddCard(viewModel);

        var peaks = viewModel.Charts!.Peaks;
        Assert.That(peaks, Has.Count.EqualTo(2));
        Assert.Multiple(() =>
        {
            Assert.That(peaks[0].Frequency, Is.EqualTo(880.004).Within(1e-9));
            Assert.That(peaks[0].Amplitude, Is.EqualTo(0.99812).Within(1e-9));
            Assert.That(peaks[1].Frequency, Is.EqualTo(440.0021).Within(1e-9));
            Assert.That(peaks[1].Amplitude, Is.EqualTo(0.6).Within(1e-9));
        });
    }

    // The chart shows only the number above each peak; the header lists "1: <Text>" in the same order.
    [Test]
    public void Charts_HandMadeSpectrum_PeaksNumberedInOrderLargestFirst()
    {
        var viewModel = CreateViewModel();
        _nextResult = () => Task.FromResult(CreatePeakAnalysis());

        AddCard(viewModel);

        var peaks = viewModel.Charts!.Peaks;
        Assert.Multiple(() =>
        {
            Assert.That(peaks.Select(peak => peak.Number), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(
                peaks.Select(peak => peak.Text),
                Is.EqualTo(new[] { "880.004 Hz · 0.998", "440.002 Hz · 0.6" }));
        });
    }

    [Test]
    public void Charts_ZeroSpectrum_NoPeaks()
    {
        var viewModel = CreateViewModel();
        _nextResult = () => Task.FromResult(CreateStatusBarAnalysis());

        AddCard(viewModel);

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.Charts, Is.Not.Null, "precondition");
            Assert.That(viewModel.Charts!.Peaks, Is.Empty);
        });
    }

    // ===== Session: helpers =====

    private static SessionData Session(params SignalState[] signals) => new(1, "44100", "2.5", signals);

    /// <summary>Makes the store return this saved session and report that the file exists.</summary>
    private void SetSavedSession(SessionData data)
    {
        _store.Setup(s => s.Load()).Returns(new SessionLoadResult(data, null));
        _store.SetupGet(s => s.Exists).Returns(true);
    }

    /// <summary>A ViewModel after loading a saved session with these cards ("44100" Hz, "2.5" s).</summary>
    private MainViewModel LoadedViewModel(params SignalState[] signals)
    {
        SetSavedSession(Session(signals));
        var viewModel = CreateViewModel();
        viewModel.LoadSession();
        return viewModel;
    }

    private void AnswerAll(DialogAnswer answer) =>
        _dialogs.Setup(d => d.Ask(It.IsAny<string>(), It.IsAny<DialogButtons>())).Returns(answer);

    private void VerifyNothingAsked() =>
        _dialogs.Verify(d => d.Ask(It.IsAny<string>(), It.IsAny<DialogButtons>()), Times.Never);

    private void VerifyNotSavedOrDeleted()
    {
        _store.Verify(s => s.Save(It.IsAny<SessionData>()), Times.Never);
        _store.Verify(s => s.Delete(), Times.Never);
    }

    private static Exception CreateException(Type type, string message) =>
        (Exception)Activator.CreateInstance(type, message)!;

    // ===== Session: constructor =====

    [Test]
    public void Constructor_NullStore_ThrowsArgumentNullException()
    {
        Assert.That(
            () => new MainViewModel(_service.Object, _logger, null!, _dialogs.Object),
            Throws.ArgumentNullException);
    }

    [Test]
    public void Constructor_NullDialogs_ThrowsArgumentNullException()
    {
        Assert.That(
            () => new MainViewModel(_service.Object, _logger, _store.Object, null!),
            Throws.ArgumentNullException);
    }

    // ===== Session: LoadSession =====

    [Test]
    public void LoadSession_NoFile_CleanScreenNoCalculation()
    {
        var viewModel = CreateViewModel();

        viewModel.LoadSession();

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.Signals, Is.Empty);
            Assert.That(viewModel.SampleRateText, Is.EqualTo("10000"));
            Assert.That(viewModel.DurationText, Is.EqualTo("1"));
            Assert.That(viewModel.Charts, Is.Null);
            Assert.That(_calls, Is.Empty);
        });
        _dialogs.Verify(d => d.Show(It.IsAny<string>()), Times.Never);
    }

    [Test]
    public void LoadSession_TwoSignals_CardsAndCommonTextsRestored()
    {
        var viewModel = LoadedViewModel(
            new SignalState("1e3", "2", "450", false, true),
            new SignalState("3000", "0.5", "1.5", true, false));

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.SampleRateText, Is.EqualTo("44100"));
            Assert.That(viewModel.DurationText, Is.EqualTo("2.5"));
            Assert.That(viewModel.Signals, Has.Count.EqualTo(2));
            Assert.That(viewModel.Signals.Select(card => card.Number), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(viewModel.Signals[0].FrequencyText, Is.EqualTo("1e3"));
            Assert.That(viewModel.Signals[0].AmplitudeText, Is.EqualTo("2"));
            Assert.That(viewModel.Signals[0].PhaseText, Is.EqualTo("7.854"));
            Assert.That(viewModel.Signals[0].IsPhaseInRadians, Is.True);
            Assert.That(viewModel.Signals[1].FrequencyText, Is.EqualTo("3000"));
            Assert.That(viewModel.Signals[1].AmplitudeText, Is.EqualTo("0.5"));
            Assert.That(viewModel.Signals[1].PhaseText, Is.EqualTo("85.944"));
            Assert.That(viewModel.Signals[1].IsPhaseInDegrees, Is.True);
            Assert.That(viewModel.HasErrors, Is.False);
        });
    }

    [Test]
    public void LoadSession_TwoSignals_ExactlyOneCalculation()
    {
        _ = LoadedViewModel(
            new SignalState("1e3", "2", "450", false, true),
            new SignalState("3000", "0.5", "1.5", true, false));

        Assert.That(_calls, Has.Count.EqualTo(1));
        var call = _calls[0];
        Assert.Multiple(() =>
        {
            Assert.That(call.SampleRate, Is.EqualTo(44100));
            Assert.That(call.Duration, Is.EqualTo(2.5).Within(1e-9));
            Assert.That(call.Components.Select(c => c.Frequency), Is.EqualTo(new[] { 1000.0, 3000.0 }).Within(1e-9));
            Assert.That(call.Components.Select(c => c.Amplitude), Is.EqualTo(new[] { 2.0, 0.5 }).Within(1e-9));
            Assert.That(call.Components[0].Phase.Degrees, Is.EqualTo(90.0).Within(1e-9));
            Assert.That(call.Components[1].Phase.Radians, Is.EqualTo(1.5).Within(1e-9));
        });
    }

    [Test]
    public void LoadSession_FieldError_ErrorShownNoCalculation()
    {
        var viewModel = LoadedViewModel(new SignalState("abc", "1", "0", false, false));

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.Signals, Has.Count.EqualTo(1));
            Assert.That(viewModel.Signals[0].FrequencyText, Is.EqualTo("abc"));
            Assert.That(viewModel.Signals[0].HasErrors, Is.True);
            Assert.That(_calls, Is.Empty);
        });
    }

    [Test]
    public void LoadSession_CardsWorkLikeAddedOnes()
    {
        var viewModel = LoadedViewModel(
            new SignalState("1000", "1", "0", false, false),
            new SignalState("2000", "1", "0", false, false));

        viewModel.Signals[0].FrequencyText = "1500";
        viewModel.Signals[0].RemoveCommand.Execute(null);

        Assert.Multiple(() =>
        {
            Assert.That(_calls, Has.Count.EqualTo(3));
            Assert.That(viewModel.Signals, Has.Count.EqualTo(1));
            Assert.That(viewModel.Signals[0].Number, Is.EqualTo(1));
            Assert.That(viewModel.Signals[0].FrequencyText, Is.EqualTo("2000"));
        });
    }

    [Test]
    public void LoadSession_Error_ShowsMessageLogsWarningCleanScreen()
    {
        _store.Setup(s => s.Load()).Returns(new SessionLoadResult(null, "The session file is damaged."));
        var viewModel = CreateViewModel();

        viewModel.LoadSession();

        _dialogs.Verify(
            d => d.Show("The saved session could not be loaded: The session file is damaged."),
            Times.Once);
        Assert.Multiple(() =>
        {
            Assert.That(EventsAt(LogEventLevel.Warning).Count(), Is.EqualTo(1));
            Assert.That(EventsAt(LogEventLevel.Error), Is.Empty);
            Assert.That(viewModel.Signals, Is.Empty);
            Assert.That(viewModel.SampleRateText, Is.EqualTo("10000"));
            Assert.That(viewModel.DurationText, Is.EqualTo("1"));
            Assert.That(_calls, Is.Empty);
        });
    }

    // ===== Session: SessionStatusText =====

    [Test]
    public void SessionStatusText_Start_Empty()
    {
        var viewModel = CreateViewModel();

        Assert.That(viewModel.SessionStatusText, Is.EqualTo(string.Empty));
    }

    [Test]
    public void SessionStatusText_NoFile_OnlySampleRateChanged_UnsavedChanges()
    {
        var viewModel = CreateViewModel();

        viewModel.SampleRateText = "44100";

        Assert.That(viewModel.SessionStatusText, Is.EqualTo(UnsavedChanges));
    }

    [Test]
    public void SessionStatusText_AfterLoad_Empty()
    {
        var viewModel = LoadedViewModel(new SignalState("1000", "1", "450", false, true));

        Assert.That(viewModel.SessionStatusText, Is.EqualTo(string.Empty));
    }

    [TestCase("frequency text")]
    [TestCase("invalid amplitude text")]
    [TestCase("phase unit")]
    [TestCase("sample rate text")]
    [TestCase("duration text")]
    [TestCase("add")]
    [TestCase("remove")]
    [TestCase("clear screen")]
    public void SessionStatusText_ChangeAfterLoad_UnsavedChanges(string change)
    {
        var viewModel = LoadedViewModel(new SignalState("1000", "1", "0", false, false));
        var card = viewModel.Signals[0];

        switch (change)
        {
            case "frequency text":
                card.FrequencyText = "2000";
                break;
            case "invalid amplitude text":
                card.AmplitudeText = "abc";
                break;
            case "phase unit":
                card.IsPhaseInRadians = true;
                break;
            case "sample rate text":
                viewModel.SampleRateText = "48000";
                break;
            case "duration text":
                viewModel.DurationText = "3";
                break;
            case "add":
                AddCard(viewModel);
                break;
            case "remove":
                card.RemoveCommand.Execute(null);
                break;
            case "clear screen":
                viewModel.ClearScreenCommand.Execute(null);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(change), change, "Unknown change.");
        }

        Assert.That(viewModel.SessionStatusText, Is.EqualTo(UnsavedChanges));
    }

    [Test]
    public void SessionStatusText_TextChangedBack_Empty()
    {
        var viewModel = LoadedViewModel(new SignalState("1000", "1", "0", false, false));

        viewModel.Signals[0].FrequencyText = "2000";
        viewModel.Signals[0].FrequencyText = "1000";

        Assert.That(viewModel.SessionStatusText, Is.EqualTo(string.Empty));
    }

    [Test]
    public void SessionStatusText_Change_RaisesPropertyChanged()
    {
        var viewModel = CreateViewModel();
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        viewModel.DurationText = "2";

        Assert.That(changed, Does.Contain(nameof(MainViewModel.SessionStatusText)));
    }

    [Test]
    public void SessionStatusText_AfterSave_Empty()
    {
        var viewModel = CreateViewModel();
        AddCard(viewModel);
        AnswerAll(DialogAnswer.Yes);

        viewModel.CanClose();

        Assert.That(viewModel.SessionStatusText, Is.EqualTo(string.Empty));
    }

    [Test]
    public void SessionStatusText_AfterDeleteSavedSession_UnsavedChanges()
    {
        var viewModel = LoadedViewModel(new SignalState("1000", "1", "0", false, false));
        AnswerAll(DialogAnswer.Ok);

        viewModel.DeleteSavedSessionCommand.Execute(null);

        Assert.That(viewModel.SessionStatusText, Is.EqualTo(UnsavedChanges));
    }

    // ===== Session: CanClose =====

    [Test]
    public void CanClose_NothingChanged_NoFileEmptyScreen_TrueNoQuestion()
    {
        var viewModel = CreateViewModel();

        Assert.That(viewModel.CanClose(), Is.True);
        VerifyNothingAsked();
        _dialogs.Verify(d => d.Show(It.IsAny<string>()), Times.Never);
        VerifyNotSavedOrDeleted();
    }

    [Test]
    public void CanClose_NothingChanged_LoadedSession_TrueNoQuestion()
    {
        var viewModel = LoadedViewModel(new SignalState("1000", "1", "0", false, false));

        Assert.That(viewModel.CanClose(), Is.True);
        VerifyNothingAsked();
        VerifyNotSavedOrDeleted();
    }

    [Test]
    public void CanClose_Calculating_ShowsMessageFalse()
    {
        var viewModel = CreateViewModel();
        PendNextCalculation();
        AddCard(viewModel);

        Assert.That(viewModel.CanClose(), Is.False);
        _dialogs.Verify(d => d.Show("Cancel the calculation first"), Times.Once);
        VerifyNothingAsked();
        VerifyNotSavedOrDeleted();
    }

    [TestCase(DialogAnswer.Ok, true)]
    [TestCase(DialogAnswer.Cancel, false)]
    public void CanClose_CardFieldError_AsksWindowWillClose(DialogAnswer answer, bool expected)
    {
        var viewModel = CreateViewModel();
        AddCard(viewModel).FrequencyText = "abc";
        AnswerAll(answer);

        Assert.That(viewModel.CanClose(), Is.EqualTo(expected));
        _dialogs.Verify(d => d.Ask("The window will close", DialogButtons.OkCancel), Times.Once);
        _dialogs.Verify(d => d.Ask("Save the session?", It.IsAny<DialogButtons>()), Times.Never);
        VerifyNotSavedOrDeleted();
    }

    [Test]
    public void CanClose_CommonFieldError_AsksWindowWillClose()
    {
        var viewModel = CreateViewModel();
        viewModel.DurationText = "abc";
        AnswerAll(DialogAnswer.Ok);

        Assert.That(viewModel.CanClose(), Is.True);
        _dialogs.Verify(d => d.Ask("The window will close", DialogButtons.OkCancel), Times.Once);
        VerifyNotSavedOrDeleted();
    }

    [Test]
    public void CanClose_UnsavedYes_SavesCurrentDataTrue()
    {
        var viewModel = CreateViewModel();
        viewModel.SampleRateText = "44100";
        var card = AddCard(viewModel);
        card.FrequencyText = "1e3";
        card.PhaseText = "450";
        card.IsPhaseInRadians = true;
        AnswerAll(DialogAnswer.Yes);

        Assert.That(viewModel.CanClose(), Is.True);
        _dialogs.Verify(d => d.Ask("Save the session?", DialogButtons.YesNoCancel), Times.Once);
        _store.Verify(s => s.Delete(), Times.Never);
        Assert.That(_saved, Has.Count.EqualTo(1));
        var saved = _saved[0];
        Assert.Multiple(() =>
        {
            Assert.That(saved.Version, Is.EqualTo(1));
            Assert.That(saved.SampleRateText, Is.EqualTo("44100"));
            Assert.That(saved.DurationText, Is.EqualTo("1"));
            Assert.That(saved.Signals, Is.EqualTo(new[] { new SignalState("1e3", "1", "450", false, true) }));
        });
    }

    [Test]
    public void CanClose_UnsavedYesNoCards_DeletesInsteadOfSave()
    {
        var viewModel = LoadedViewModel(new SignalState("1000", "1", "0", false, false));
        viewModel.Signals[0].RemoveCommand.Execute(null);
        AnswerAll(DialogAnswer.Yes);

        Assert.That(viewModel.CanClose(), Is.True);
        _store.Verify(s => s.Delete(), Times.Once);
        _store.Verify(s => s.Save(It.IsAny<SessionData>()), Times.Never);
    }

    [Test]
    public void CanClose_UnsavedNo_TrueWithoutSave()
    {
        var viewModel = CreateViewModel();
        AddCard(viewModel);
        AnswerAll(DialogAnswer.No);

        Assert.That(viewModel.CanClose(), Is.True);
        VerifyNotSavedOrDeleted();
    }

    [Test]
    public void CanClose_UnsavedCancel_False()
    {
        var viewModel = CreateViewModel();
        AddCard(viewModel);
        AnswerAll(DialogAnswer.Cancel);

        Assert.That(viewModel.CanClose(), Is.False);
        VerifyNotSavedOrDeleted();
    }

    [TestCase(typeof(IOException))]
    [TestCase(typeof(UnauthorizedAccessException))]
    public void CanClose_SaveThrows_ShowsMessageLogsErrorFalse(Type exceptionType)
    {
        _store.Setup(s => s.Save(It.IsAny<SessionData>())).Throws(CreateException(exceptionType, "Disk full"));
        var viewModel = CreateViewModel();
        AddCard(viewModel);
        AnswerAll(DialogAnswer.Yes);

        Assert.That(viewModel.CanClose(), Is.False);
        _dialogs.Verify(d => d.Show("The session could not be saved: Disk full"), Times.Once);
        Assert.That(EventsAt(LogEventLevel.Error).Count(), Is.EqualTo(1));
    }

    // ===== Session: Clear screen =====

    [Test]
    public void ClearScreen_RemovesCardsKeepsCommonTexts_StoreUntouched()
    {
        var viewModel = CreateViewModel();
        viewModel.SampleRateText = "44100";
        viewModel.DurationText = "2.5";
        AddCard(viewModel);
        AddCard(viewModel);

        viewModel.ClearScreenCommand.Execute(null);

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.Signals, Is.Empty);
            Assert.That(viewModel.SampleRateText, Is.EqualTo("44100"));
            Assert.That(viewModel.DurationText, Is.EqualTo("2.5"));
            Assert.That(viewModel.Charts, Is.Null);
        });
        VerifyNotSavedOrDeleted();
        VerifyNothingAsked();
    }

    [Test]
    public void ClearScreen_NoCards_Disabled()
    {
        var viewModel = CreateViewModel();

        Assert.That(viewModel.ClearScreenCommand.CanExecute(null), Is.False);
    }

    [Test]
    public void ClearScreen_WithCards_Enabled()
    {
        var viewModel = CreateViewModel();
        AddCard(viewModel);

        Assert.That(viewModel.ClearScreenCommand.CanExecute(null), Is.True);
    }

    [Test]
    public void ClearScreen_WhileCalculating_Disabled()
    {
        var viewModel = CreateViewModel();
        PendNextCalculation();
        AddCard(viewModel);

        Assert.That(viewModel.ClearScreenCommand.CanExecute(null), Is.False);
    }

    [Test]
    public void ClearScreen_AddCard_RaisesCanExecuteChanged()
    {
        var viewModel = CreateViewModel();
        var counter = new CanExecuteChangedCounter(viewModel.ClearScreenCommand);

        AddCard(viewModel);

        Assert.That(counter.Count, Is.GreaterThan(0));
    }

    // ===== Session: Delete saved session =====

    [Test]
    public void DeleteSavedSession_Ok_Deletes()
    {
        var viewModel = LoadedViewModel(new SignalState("1000", "1", "0", false, false));
        AnswerAll(DialogAnswer.Ok);

        viewModel.DeleteSavedSessionCommand.Execute(null);

        _dialogs.Verify(
            d => d.Ask("Delete the saved session? This cannot be undone.", DialogButtons.OkCancel),
            Times.Once);
        _store.Verify(s => s.Delete(), Times.Once);
    }

    [Test]
    public void DeleteSavedSession_Cancel_NothingDeleted()
    {
        var viewModel = LoadedViewModel(new SignalState("1000", "1", "0", false, false));
        AnswerAll(DialogAnswer.Cancel);

        viewModel.DeleteSavedSessionCommand.Execute(null);

        _store.Verify(s => s.Delete(), Times.Never);
    }

    [Test]
    public void DeleteSavedSession_Ok_ScreenUntouched()
    {
        var viewModel = LoadedViewModel(new SignalState("1000", "1", "0", false, false));
        AnswerAll(DialogAnswer.Ok);

        viewModel.DeleteSavedSessionCommand.Execute(null);

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.Signals, Has.Count.EqualTo(1));
            Assert.That(viewModel.Signals[0].FrequencyText, Is.EqualTo("1000"));
            Assert.That(viewModel.SampleRateText, Is.EqualTo("44100"));
            Assert.That(viewModel.DurationText, Is.EqualTo("2.5"));
        });
    }

    [TestCase(false, false)]
    [TestCase(true, true)]
    public void DeleteSavedSession_EnabledOnlyWhenFileExists(bool exists, bool expected)
    {
        _store.SetupGet(s => s.Exists).Returns(exists);
        var viewModel = CreateViewModel();

        Assert.That(viewModel.DeleteSavedSessionCommand.CanExecute(null), Is.EqualTo(expected));
    }

    [Test]
    public void DeleteSavedSession_Ok_RaisesCanExecuteChanged()
    {
        var viewModel = LoadedViewModel(new SignalState("1000", "1", "0", false, false));
        var counter = new CanExecuteChangedCounter(viewModel.DeleteSavedSessionCommand);
        AnswerAll(DialogAnswer.Ok);

        viewModel.DeleteSavedSessionCommand.Execute(null);

        Assert.That(counter.Count, Is.GreaterThan(0));
    }

    [TestCase(typeof(IOException))]
    [TestCase(typeof(UnauthorizedAccessException))]
    public void DeleteSavedSession_DeleteThrows_ShowsMessageLogsError(Type exceptionType)
    {
        _store.Setup(s => s.Delete()).Throws(CreateException(exceptionType, "Access denied"));
        var viewModel = LoadedViewModel(new SignalState("1000", "1", "0", false, false));
        AnswerAll(DialogAnswer.Ok);

        Assert.That(() => viewModel.DeleteSavedSessionCommand.Execute(null), Throws.Nothing);
        _dialogs.Verify(d => d.Show("The saved session could not be deleted: Access denied"), Times.Once);
        Assert.That(EventsAt(LogEventLevel.Error).Count(), Is.EqualTo(1));
    }

    // ===== Session: more cases =====

    [Test]
    public void LoadSession_CardAboveNyquist_WarningShownAtOnce()
    {
        SetSavedSession(new SessionData(1, "10000", "1", [new SignalState("6000", "1", "0", false, false)]));
        var viewModel = CreateViewModel();
        PendNextCalculation();

        viewModel.LoadSession();

        Assert.That(
            viewModel.NyquistWarnings,
            Is.EqualTo(new[]
            {
                "Signal 1: 6000 Hz is above the Nyquist frequency (5000 Hz). In the spectrum it appears at 4000 Hz (aliasing).",
            }));
    }

    [Test]
    public void CanClose_CalculatingAndUnsavedChanges_OnlyCancelMessageFalse()
    {
        var viewModel = LoadedViewModel(new SignalState("1000", "1", "0", false, false));
        PendNextCalculation();
        viewModel.Signals[0].FrequencyText = "2000";
        AnswerAll(DialogAnswer.Yes);

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.IsCalculating, Is.True, "precondition");
            Assert.That(viewModel.SessionStatusText, Is.EqualTo(UnsavedChanges), "precondition");
        });
        Assert.That(viewModel.CanClose(), Is.False);
        _dialogs.Verify(d => d.Show("Cancel the calculation first"), Times.Once);
        _dialogs.Verify(d => d.Show(It.IsAny<string>()), Times.Once);
        VerifyNothingAsked();
        VerifyNotSavedOrDeleted();
    }

    [Test]
    public void CanClose_FieldErrorAndUnsavedChanges_OnlyWindowWillCloseNoSaveOnOk()
    {
        var viewModel = LoadedViewModel(new SignalState("1000", "1", "0", false, false));
        viewModel.DurationText = "3";
        viewModel.Signals[0].AmplitudeText = "abc";
        AnswerAll(DialogAnswer.Ok);

        Assert.That(viewModel.SessionStatusText, Is.EqualTo(UnsavedChanges), "precondition");
        Assert.That(viewModel.CanClose(), Is.True);
        _dialogs.Verify(d => d.Ask("The window will close", DialogButtons.OkCancel), Times.Once);
        _dialogs.Verify(d => d.Ask(It.IsAny<string>(), It.IsAny<DialogButtons>()), Times.Once);
        _dialogs.Verify(d => d.Ask("Save the session?", It.IsAny<DialogButtons>()), Times.Never);
        VerifyNotSavedOrDeleted();
    }

    // ===== Closing guard =====

    [Test]
    public void MainViewModel_IsCloseGuard()
    {
        var viewModel = CreateViewModel();

        Assert.That(viewModel, Is.InstanceOf<ICloseGuard>());
    }
}
