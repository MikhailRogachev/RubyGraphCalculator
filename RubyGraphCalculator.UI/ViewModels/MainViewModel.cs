using System.Collections.ObjectModel;
using System.Globalization;
using RubyGraphCalculator.Core.Contracts;
using RubyGraphCalculator.Core.Signals;
using RubyGraphCalculator.UI.Commands;
using Serilog;

namespace RubyGraphCalculator.UI.ViewModels;

/// <summary>
/// The main window: the signal cards, the common fields (sample rate, duration) and the chart data.
/// </summary>
/// <remarks>
/// The View binds the text fields with <c>UpdateSourceTrigger=LostFocus</c>: setting a text property
/// means the user has left the field. A calculation starts when a card commits a value, a common field
/// commits a new valid value, or a card is added or removed.
/// </remarks>
public sealed class MainViewModel : ViewModelBase
{
    private const int DefaultSampleRate = 10000;
    private const double DefaultDuration = 1.0;

    private const string ReadyStatus = "Ready";
    private const string CalculatingStatus = "Calculating…";
    private const string FailedStatus = "Calculation failed";

    private readonly ISignalAnalysisService _service;
    private readonly ILogger _logger;

    private string _sampleRateText;
    private string _durationText;

    // Last valid values: the calculation uses them, a commit compares with them.
    private int _sampleRate = DefaultSampleRate;
    private double _duration = DefaultDuration;

    private bool _isCalculating;
    private string _statusText = ReadyStatus;
    private ChartData? _charts;

    // Set only while a calculation runs.
    private CancellationTokenSource? _cancellation;

    // The running calculation. It never fails (every exception is handled inside), so it is never left unobserved.
    private Task _calculation = Task.CompletedTask;

    /// <summary>Creates the main window ViewModel with no cards.</summary>
    /// <param name="service">Calculates the sum of the signals and its spectrum.</param>
    /// <param name="logger">Logs cancelled and failed calculations.</param>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public MainViewModel(ISignalAnalysisService service, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(logger);

        _service = service;
        _logger = logger;

        _sampleRateText = DefaultSampleRate.ToString(CultureInfo.InvariantCulture);
        _durationText = DefaultDuration.ToString(CultureInfo.InvariantCulture);

        AddSignalCommand = new RelayCommand(
            AddSignal, () => !IsCalculating && Signals.Count < SignalLimits.MaxComponents);
        CancelCalculationCommand = new RelayCommand(() => _cancellation?.Cancel(), () => IsCalculating);
    }

    /// <summary>The signal cards, 0 to 4.</summary>
    public ObservableCollection<SignalViewModel> Signals { get; } = [];

    /// <summary>Sample rate in Hz as entered; a whole number.</summary>
    public string SampleRateText
    {
        get => _sampleRateText;
        set
        {
            var text = SetInputText(ref _sampleRateText, value);

            NumberInput.TryParseWholeNumber(text, out var sampleRate, out var error);
            if (error is null)
            {
                var check = SignalValidator.CheckSampleRate(sampleRate);
                error = check.IsValid ? null : RangeErrorMessages.Format(check);
            }

            if (ApplyError(error) && sampleRate != _sampleRate)
            {
                _sampleRate = sampleRate;
                RequestCalculation();
            }
        }
    }

    /// <summary>Duration in seconds as entered.</summary>
    public string DurationText
    {
        get => _durationText;
        set
        {
            var text = SetInputText(ref _durationText, value);

            NumberInput.TryParseNumber(text, out var duration, out var error);
            if (error is null)
            {
                var check = SignalValidator.CheckDuration(duration);
                error = check.IsValid ? null : RangeErrorMessages.Format(check);
            }

            if (ApplyError(error) && duration != _duration)
            {
                _duration = duration;
                RequestCalculation();
            }
        }
    }

    /// <summary>Adds a card with the default values; disabled with 4 cards and while calculating.</summary>
    public RelayCommand AddSignalCommand { get; }

    /// <summary>Cancels the running calculation; enabled only while calculating.</summary>
    public RelayCommand CancelCalculationCommand { get; }

    /// <summary>True while a calculation runs. The View disables the input fields through it.</summary>
    public bool IsCalculating
    {
        get => _isCalculating;
        private set => SetProperty(ref _isCalculating, value);
    }

    /// <summary>"Ready", "Calculating…" or "Calculation failed".</summary>
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    /// <summary>Data of both charts, or null for empty charts.</summary>
    public ChartData? Charts
    {
        get => _charts;
        private set => SetProperty(ref _charts, value);
    }

    /// <summary>Sets or clears the error of the calling property.</summary>
    /// <returns>True if there is no error.</returns>
    private bool ApplyError(string? error, [System.Runtime.CompilerServices.CallerMemberName] string propertyName = "")
    {
        if (error is null)
        {
            ClearErrors(propertyName);
            return true;
        }

        SetErrors(propertyName, [error]);
        return false;
    }

    private void AddSignal()
    {
        if (Signals.Count >= SignalLimits.MaxComponents)
        {
            return;
        }

        var card = new SignalViewModel(RemoveSignal, () => !IsCalculating);
        card.ValueCommitted += OnCardValueCommitted;
        Signals.Add(card);

        OnSignalsChanged();
    }

    private void RemoveSignal(SignalViewModel card)
    {
        if (!Signals.Remove(card))
        {
            return;
        }

        card.ValueCommitted -= OnCardValueCommitted;

        OnSignalsChanged();
    }

    private void OnSignalsChanged()
    {
        for (var i = 0; i < Signals.Count; i++)
        {
            Signals[i].Number = i + 1;
        }

        AddSignalCommand.RaiseCanExecuteChanged();
        RequestCalculation();
    }

    private void OnCardValueCommitted(object? sender, EventArgs e) => RequestCalculation();

    /// <summary>
    /// Starts a calculation if there is at least one card and no field has an error.
    /// With no cards the charts are cleared; with an error the charts keep the last valid result.
    /// </summary>
    private void RequestCalculation()
    {
        if (Signals.Count == 0)
        {
            Charts = null;
            return;
        }

        // The View disables the fields, Add and Remove while calculating, so no trigger comes from it then.
        if (IsCalculating || HasErrors || Signals.Any(card => card.HasErrors))
        {
            return;
        }

        // A snapshot: the service never sees the live collection.
        var components = Signals.Select(card => card.ToComponent()!).ToArray();

        _calculation = StartCalculation(components, _sampleRate, _duration);
    }

    /// <summary>Runs one calculation. Never throws: every exception is handled and logged here.</summary>
    private async Task StartCalculation(SineComponent[] components, int sampleRate, double duration)
    {
        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        StatusText = CalculatingStatus;
        SetCalculating(true);

        try
        {
            // No ConfigureAwait(false): the code below sets bound properties and must run on the UI thread.
            var analysis = await _service.AnalyzeAsync(components, sampleRate, duration, cancellation.Token);

            Charts = new ChartData(
                analysis.Signal.Values,
                sampleRate,
                components.Sum(component => component.Amplitude),
                analysis.Spectrum.Frequencies,
                analysis.Spectrum.Amplitudes);
            StatusText = ReadyStatus;
        }
        catch (OperationCanceledException exception)
        {
            Charts = null;
            StatusText = ReadyStatus;
            _logger.Debug(exception, "Calculation cancelled");
        }
        catch (Exception exception)
        {
            Charts = null;
            StatusText = FailedStatus;
            _logger.Error(
                exception,
                "Calculation failed for {ComponentCount} signals, {SampleRate} Hz, {Duration} s",
                components.Length,
                sampleRate,
                duration);
        }
        finally
        {
            _cancellation = null;
            SetCalculating(false);
        }
    }

    private void SetCalculating(bool isCalculating)
    {
        IsCalculating = isCalculating;

        AddSignalCommand.RaiseCanExecuteChanged();
        CancelCalculationCommand.RaiseCanExecuteChanged();

        foreach (var card in Signals)
        {
            card.RemoveCommand.RaiseCanExecuteChanged();
        }
    }
}
