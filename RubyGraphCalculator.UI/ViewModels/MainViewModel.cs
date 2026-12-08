using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Text.Json;
using RubyGraphCalculator.Core.Contracts;
using RubyGraphCalculator.Core.Signals;
using RubyGraphCalculator.Core.Spectrum;
using RubyGraphCalculator.UI.Commands;
using RubyGraphCalculator.UI.Services;
using Serilog;
using static System.FormattableString;

namespace RubyGraphCalculator.UI.ViewModels;

/// <summary>
/// The main window: the signal cards, the common fields (sample rate, duration) and the chart data.
/// </summary>
/// <remarks>
/// The View binds the text fields with <c>UpdateSourceTrigger=LostFocus</c>: setting a text property
/// means the user has left the field. A calculation starts when a card commits a value, a common field
/// commits a new valid value, or a card is added or removed.
/// </remarks>
public sealed class MainViewModel : ViewModelBase, ICloseGuard
{
    private const int DefaultSampleRate = 10000;
    private const double DefaultDuration = 1.0;

    private const string ReadyStatus = "Ready";
    private const string CalculatingStatus = "Calculating…";
    private const string FailedStatus = "Calculation failed";

    private const int SessionVersion = 1;
    private const string UnsavedChangesStatus = "Unsaved changes";

    // Numbers in messages for the user: no trailing zeros, no thousands separators (22050.5, not 22,050.50).
    private const string MessageNumberFormat = "0.###";

    private readonly ISignalAnalysisService _service;
    private readonly ILogger _logger;
    private readonly ISessionStore _store;
    private readonly IDialogService _dialogs;

    private string _sampleRateText;
    private string _durationText;

    // Last valid values: the calculation uses them, a commit compares with them.
    private int _sampleRate = DefaultSampleRate;
    private double _duration = DefaultDuration;

    private bool _isCalculating;
    private string _statusText = ReadyStatus;
    private ChartData? _charts;
    private IReadOnlyList<string> _nyquistWarnings = Array.Empty<string>();

    // Set only while a calculation runs.
    private CancellationTokenSource? _cancellation;

    // The JSON text of the last saved or loaded session, or of the default state when there is none.
    // JSON texts are compared, not records: records compare their lists by reference.
    private string _sessionReference;
    private string _sessionStatusText = string.Empty;

    /// <summary>Creates the main window ViewModel with no cards.</summary>
    /// <param name="service">Calculates the sum of the signals and its spectrum.</param>
    /// <param name="logger">Logs cancelled and failed calculations and session errors.</param>
    /// <param name="store">Keeps the saved session.</param>
    /// <param name="dialogs">Shows messages and asks questions.</param>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public MainViewModel(ISignalAnalysisService service, ILogger logger, ISessionStore store, IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(dialogs);

        _service = service;
        _logger = logger;
        _store = store;
        _dialogs = dialogs;

        _sampleRateText = DefaultSampleRate.ToString(CultureInfo.InvariantCulture);
        _durationText = DefaultDuration.ToString(CultureInfo.InvariantCulture);
        _sessionReference = DefaultSessionJson;

        AddSignalCommand = new RelayCommand(
            AddSignal, () => !IsCalculating && Signals.Count < SignalLimits.MaxComponents);
        CancelCalculationCommand = new RelayCommand(() => _cancellation?.Cancel(), () => IsCalculating);
        ClearScreenCommand = new RelayCommand(ClearScreen, () => !IsCalculating && Signals.Count > 0);
        DeleteSavedSessionCommand = new RelayCommand(DeleteSavedSession, () => _store.Exists);
    }

    /// <summary>The JSON text of the default state: "10000" Hz, "1" s, no cards.</summary>
    private static string DefaultSessionJson => ToJson(new SessionData(
        SessionVersion,
        DefaultSampleRate.ToString(CultureInfo.InvariantCulture),
        DefaultDuration.ToString(CultureInfo.InvariantCulture),
        []));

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

            UpdateSessionStatus();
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

            UpdateSessionStatus();
        }
    }

    /// <summary>Adds a card with the default values; disabled with 4 cards and while calculating.</summary>
    public RelayCommand AddSignalCommand { get; }

    /// <summary>Cancels the running calculation; enabled only while calculating.</summary>
    public RelayCommand CancelCalculationCommand { get; }

    /// <summary>Removes all cards; the sample rate, the duration and the saved file stay. Enabled only with cards.</summary>
    public RelayCommand ClearScreenCommand { get; }

    /// <summary>Deletes the saved session after a confirmation; the screen stays. Enabled only when it exists.</summary>
    public RelayCommand DeleteSavedSessionCommand { get; }

    /// <summary>"Unsaved changes" when the screen differs from the saved session (or the defaults); otherwise "".</summary>
    public string SessionStatusText
    {
        get => _sessionStatusText;
        private set => SetProperty(ref _sessionStatusText, value);
    }

    /// <summary>
    /// Loads the saved session on start: restores the cards and calculates once. A load error is shown,
    /// logged as a Warning, and leaves a clean screen.
    /// </summary>
    public void LoadSession()
    {
        var result = _store.Load();

        if (result.Error is not null)
        {
            _logger.Warning("The saved session could not be loaded: {Error}", result.Error);
            _dialogs.Show($"The saved session could not be loaded: {result.Error}");
            return;
        }

        if (result.Data is null)
        {
            return;
        }

        RemoveAllCards();

        // No cards yet, so the common fields start no calculation.
        SampleRateText = result.Data.SampleRateText;
        DurationText = result.Data.DurationText;

        foreach (var state in result.Data.Signals.Take(SignalLimits.MaxComponents))
        {
            var card = CreateCard();
            card.Restore(state);
            AttachCard(card);
        }

        // One calculation for all cards (none if any field has an error), and the Nyquist warnings.
        OnSignalsChanged();

        // The screen as restored is the reference: what the user sees now is "the saved session".
        _sessionReference = ToJson(CurrentSession());
        UpdateSessionStatus();
        DeleteSavedSessionCommand.RaiseCanExecuteChanged();
    }

    /// <summary>
    /// Called when the window is closing, checked in this order: a running calculation keeps the window open;
    /// a field error asks "The window will close" and saves nothing; unsaved changes ask "Save the session?".
    /// </summary>
    /// <returns>True if the window may close.</returns>
    public bool CanClose()
    {
        if (IsCalculating)
        {
            _dialogs.Show("Cancel the calculation first");
            return false;
        }

        if (HasErrors || Signals.Any(card => card.HasErrors))
        {
            return _dialogs.Ask("The window will close", DialogButtons.OkCancel) == DialogAnswer.Ok;
        }

        if (!IsSessionChanged())
        {
            return true;
        }

        return _dialogs.Ask("Save the session?", DialogButtons.YesNoCancel) switch
        {
            DialogAnswer.Yes => SaveSession(),
            DialogAnswer.No => true,
            _ => false,
        };
    }

    /// <summary>
    /// Saves the current session; an empty one (no cards) deletes the file instead.
    /// A failure is shown and logged.
    /// </summary>
    /// <returns>True if saved.</returns>
    private bool SaveSession()
    {
        var session = CurrentSession();

        try
        {
            if (session.Signals.Count == 0)
            {
                _store.Delete();
                _sessionReference = DefaultSessionJson;
            }
            else
            {
                _store.Save(session);
                _sessionReference = ToJson(session);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.Error(exception, "The session could not be saved");
            _dialogs.Show($"The session could not be saved: {exception.Message}");
            return false;
        }
        finally
        {
            DeleteSavedSessionCommand.RaiseCanExecuteChanged();
        }

        UpdateSessionStatus();
        return true;
    }

    /// <summary>Removes all cards; the common fields and the saved file stay.</summary>
    private void ClearScreen()
    {
        if (Signals.Count == 0)
        {
            return;
        }

        RemoveAllCards();
        OnSignalsChanged();
    }

    /// <summary>Deletes the saved session after a confirmation; the screen stays. A failure is shown and logged.</summary>
    private void DeleteSavedSession()
    {
        if (_dialogs.Ask("Delete the saved session? This cannot be undone.", DialogButtons.OkCancel)
            != DialogAnswer.Ok)
        {
            return;
        }

        try
        {
            _store.Delete();

            // With no saved session the default state is the reference.
            _sessionReference = DefaultSessionJson;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.Error(exception, "The saved session could not be deleted");
            _dialogs.Show($"The saved session could not be deleted: {exception.Message}");
        }
        finally
        {
            DeleteSavedSessionCommand.RaiseCanExecuteChanged();
        }

        UpdateSessionStatus();
    }

    /// <summary>The screen as a session: the field texts and the state of every card.</summary>
    private SessionData CurrentSession() =>
        new(SessionVersion, SampleRateText, DurationText, Signals.Select(card => card.GetState()).ToArray());

    private static string ToJson(SessionData session) => JsonSerializer.Serialize(session);

    private bool IsSessionChanged() => ToJson(CurrentSession()) != _sessionReference;

    private void UpdateSessionStatus() =>
        SessionStatusText = IsSessionChanged() ? UnsavedChangesStatus : string.Empty;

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
        private set
        {
            // The status bar texts are taken from the charts, so they change together.
            if (SetProperty(ref _charts, value))
            {
                OnPropertyChanged(nameof(SampleCountText));
                OnPropertyChanged(nameof(SpectrumStepText));
            }
        }
    }

    /// <summary>
    /// One line per card whose frequency is above the Nyquist frequency of the last valid sample rate.
    /// Replaced by a new list each time it is recomputed.
    /// </summary>
    public IReadOnlyList<string> NyquistWarnings
    {
        get => _nyquistWarnings;
        private set => SetProperty(ref _nyquistWarnings, value);
    }

    /// <summary>"Samples: N" for the shown charts; "" while <see cref="Charts"/> is null.</summary>
    public string SampleCountText =>
        Charts is null ? string.Empty : Invariant($"Samples: {Charts.SumValues.Length}");

    /// <summary>"Spectrum step: X Hz" for the shown charts; "" while <see cref="Charts"/> is null.</summary>
    /// <remarks>The step is the frequency of the second spectrum point (the first one is 0 Hz).</remarks>
    public string SpectrumStepText =>
        Charts is null || Charts.SpectrumFrequencies.Length < 2
            ? string.Empty
            : $"Spectrum step: {FormatNumber(Charts.SpectrumFrequencies[1])} Hz";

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

        AttachCard(CreateCard());

        OnSignalsChanged();
    }

    private SignalViewModel CreateCard() => new(RemoveSignal, () => !IsCalculating);

    private void AttachCard(SignalViewModel card)
    {
        card.ValueCommitted += OnCardValueCommitted;
        card.ErrorsChanged += OnCardErrorsChanged;
        card.PropertyChanged += OnCardPropertyChanged;
        Signals.Add(card);
    }

    private void DetachCard(SignalViewModel card)
    {
        card.ValueCommitted -= OnCardValueCommitted;
        card.ErrorsChanged -= OnCardErrorsChanged;
        card.PropertyChanged -= OnCardPropertyChanged;
    }

    private void RemoveSignal(SignalViewModel card)
    {
        if (!Signals.Remove(card))
        {
            return;
        }

        DetachCard(card);

        OnSignalsChanged();
    }

    /// <summary>Removes every card without starting anything; the caller calls <see cref="OnSignalsChanged"/>.</summary>
    private void RemoveAllCards()
    {
        foreach (var card in Signals)
        {
            DetachCard(card);
        }

        Signals.Clear();
    }

    private void OnSignalsChanged()
    {
        for (var i = 0; i < Signals.Count; i++)
        {
            Signals[i].Number = i + 1;
        }

        AddSignalCommand.RaiseCanExecuteChanged();
        ClearScreenCommand.RaiseCanExecuteChanged();
        RequestCalculation();
        UpdateSessionStatus();
    }

    private void OnCardValueCommitted(object? sender, EventArgs e) => RequestCalculation();

    // Any field text or phase unit of a card is part of the session.
    private void OnCardPropertyChanged(object? sender, PropertyChangedEventArgs e) => UpdateSessionStatus();

    // A field fixed to its last valid value raises no ValueCommitted: without this, its warning would not come back.
    private void OnCardErrorsChanged(object? sender, System.ComponentModel.DataErrorsChangedEventArgs e) =>
        UpdateNyquistWarnings();

    /// <summary>
    /// Recomputes the Nyquist warnings at once, without waiting for the calculation: cards with errors are skipped,
    /// the last valid sample rate and the current card numbers are used. One line per card above or exactly at
    /// Nyquist, in card order. Always a new list.
    /// </summary>
    private void UpdateNyquistWarnings()
    {
        var warnings = new List<string>();

        foreach (var card in Signals)
        {
            var component = card.ToComponent();
            if (component is null)
            {
                continue;
            }

            var frequency = component.Frequency;

            if (Aliasing.IsAtNyquist(frequency, _sampleRate))
            {
                // Two samples per period hit the same points of every period: at 0° the zero crossings.
                warnings.Add(
                    $"Signal {card.Number}: {FormatNumber(frequency)} Hz is exactly the Nyquist frequency. " +
                    "Its samples depend on the phase: at 0° they are all zero.");
            }
            else if (Aliasing.IsAboveNyquist(frequency, _sampleRate))
            {
                var apparent = Aliasing.ApparentFrequency(frequency, _sampleRate);
                warnings.Add(
                    $"Signal {card.Number}: {FormatNumber(frequency)} Hz is above the Nyquist frequency " +
                    $"({FormatNumber(_sampleRate / 2.0)} Hz). In the spectrum it appears at {FormatNumber(apparent)} Hz (aliasing).");
            }
        }

        NyquistWarnings = warnings.AsReadOnly();
    }

    private static string FormatNumber(double value) =>
        value.ToString(MessageNumberFormat, CultureInfo.InvariantCulture);

    /// <summary>
    /// Starts a calculation if there is at least one card and no field has an error.
    /// With no cards the charts are cleared; with an error the charts keep the last valid result.
    /// </summary>
    private void RequestCalculation()
    {
        // Every event that can start a calculation also changes what the warnings depend on.
        UpdateNyquistWarnings();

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

        // The task is discarded on purpose: StartCalculation handles every exception itself, so it never faults.
        _ = StartCalculation(components, _sampleRate, _duration);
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
                analysis.Spectrum.Amplitudes,
                SignalView.InitialSpan(components, duration),
                CreatePeakLabels(analysis.Spectrum, duration));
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

    /// <summary>
    /// Labels of the spectrum peaks in the order <see cref="PeakFinder.Find"/> returns them (largest first):
    /// "&lt;frequency&gt; Hz · &lt;amplitude&gt;", both with "0.###", numbered 1 … 4 in that order.
    /// </summary>
    /// <remarks>
    /// Runs on the UI thread after the await: one pass over the spectrum, a few milliseconds.
    /// The snapshot duration lets <see cref="PeakFinder"/> drop the side lobes of zero-padding.
    /// </remarks>
    private static PeakLabel[] CreatePeakLabels(AmplitudeSpectrum spectrum, double duration) =>
        PeakFinder.Find(spectrum, duration)
            .Select((peak, index) => new PeakLabel(
                peak.Frequency,
                peak.Amplitude,
                $"{FormatNumber(peak.Frequency)} Hz · {FormatNumber(peak.Amplitude)}",
                index + 1))
            .ToArray();

    private void SetCalculating(bool isCalculating)
    {
        IsCalculating = isCalculating;

        AddSignalCommand.RaiseCanExecuteChanged();
        CancelCalculationCommand.RaiseCanExecuteChanged();
        ClearScreenCommand.RaiseCanExecuteChanged();

        foreach (var card in Signals)
        {
            card.RemoveCommand.RaiseCanExecuteChanged();
        }
    }
}
