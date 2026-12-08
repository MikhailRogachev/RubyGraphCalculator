using System.Globalization;
using System.Runtime.CompilerServices;
using RubyGraphCalculator.Core.Angles;
using RubyGraphCalculator.Core.Contracts;
using RubyGraphCalculator.Core.Signals;
using RubyGraphCalculator.UI.Commands;
using RubyGraphCalculator.UI.Services;
using static System.FormattableString;

namespace RubyGraphCalculator.UI.ViewModels;

/// <summary>
/// One signal card: frequency, amplitude and phase of a sine wave, entered as text.
/// </summary>
/// <remarks>
/// The View binds the text fields with <c>UpdateSourceTrigger=LostFocus</c>: setting a text property
/// means the user has left the field. The value is validated then, and <see cref="ValueCommitted"/>
/// is raised if it is valid and differs from the last valid value of that field.
/// </remarks>
public sealed class SignalViewModel : ViewModelBase
{
    private const double DefaultFrequency = 440.0;
    private const double DefaultAmplitude = 1.0;
    private const double DefaultPhaseDegrees = 0.0;

    private readonly Action<SignalViewModel> _remove;

    private int _number;

    private string _frequencyText;
    private string _amplitudeText;
    private string _phaseText;

    // Last valid values: ToComponent uses them, ValueCommitted compares with them.
    private double _frequency = DefaultFrequency;
    private double _amplitude = DefaultAmplitude;

    // The exact phase, kept apart from the text: the number and unit it was entered in, and the text itself.
    // Switching back to that unit shows the entered text again, so 450° → 7.854 rad → 450° never becomes 449.999°.
    private double _phaseValue = DefaultPhaseDegrees;
    private bool _isPhaseValueInRadians;
    private string _phaseEnteredText;

    private bool _isPhaseInRadians;

    // True while Restore fills the card: no ValueCommitted then.
    private bool _isRestoring;

    /// <summary>Creates a card with the working values 440 Hz, amplitude 1 and phase 0°.</summary>
    /// <param name="remove">Called with this card when the user removes it.</param>
    /// <param name="canRemove">Whether the card can be removed now; null → always.</param>
    /// <exception cref="ArgumentNullException"><paramref name="remove"/> is null.</exception>
    public SignalViewModel(Action<SignalViewModel> remove, Func<bool>? canRemove = null)
    {
        ArgumentNullException.ThrowIfNull(remove);

        _remove = remove;
        RemoveCommand = new RelayCommand(() => _remove(this), canRemove);

        _frequencyText = DefaultFrequency.ToString(CultureInfo.InvariantCulture);
        _amplitudeText = DefaultAmplitude.ToString(CultureInfo.InvariantCulture);
        _phaseText = DefaultPhaseDegrees.ToString(CultureInfo.InvariantCulture);
        _phaseEnteredText = _phaseText;
    }

    /// <summary>
    /// Raised when the user leaves a field whose new value is valid and differs from the last valid value.
    /// Never raised by switching the phase unit.
    /// </summary>
    public event EventHandler? ValueCommitted;

    /// <summary>Card number, set by <c>MainViewModel</c>.</summary>
    public int Number
    {
        get => _number;
        set
        {
            if (SetProperty(ref _number, value))
            {
                OnPropertyChanged(nameof(Title));
            }
        }
    }

    /// <summary>Card header: "Signal {Number}".</summary>
    public string Title => Invariant($"Signal {Number}");

    /// <summary>Frequency in Hz as entered.</summary>
    public string FrequencyText
    {
        get => _frequencyText;
        set
        {
            var text = SetInputText(ref _frequencyText, value);
            if (TryReadValue(text, SignalValidator.CheckFrequency, out var frequency) && frequency != _frequency)
            {
                _frequency = frequency;
                OnValueCommitted();
            }
        }
    }

    /// <summary>Amplitude as entered.</summary>
    public string AmplitudeText
    {
        get => _amplitudeText;
        set
        {
            var text = SetInputText(ref _amplitudeText, value);
            if (TryReadValue(text, SignalValidator.CheckAmplitude, out var amplitude) && amplitude != _amplitude)
            {
                _amplitude = amplitude;
                OnValueCommitted();
            }
        }
    }

    /// <summary>Phase as entered, in the selected unit.</summary>
    public string PhaseText
    {
        get => _phaseText;
        set
        {
            var text = SetInputText(ref _phaseText, value);

            // Any finite angle is allowed: there is no range check.
            if (TryReadValue(text, check: null, out var phase))
            {
                var previousRadians = PhaseAngle.Radians;

                _phaseValue = phase;
                _isPhaseValueInRadians = _isPhaseInRadians;
                _phaseEnteredText = text;

                // The charts depend only on the angle: 0 → 360 changes nothing.
                if (PhaseAngle.Radians != previousRadians)
                {
                    OnValueCommitted();
                }
            }

            OnPropertyChanged(nameof(PhaseHint));
        }
    }

    /// <summary>True when the phase is entered in degrees; always the opposite of <see cref="IsPhaseInRadians"/>.</summary>
    public bool IsPhaseInDegrees
    {
        get => !_isPhaseInRadians;
        set => SetPhaseUnit(inRadians: !value);
    }

    /// <summary>True when the phase is entered in radians; always the opposite of <see cref="IsPhaseInDegrees"/>.</summary>
    public bool IsPhaseInRadians
    {
        get => _isPhaseInRadians;
        set => SetPhaseUnit(inRadians: value);
    }

    /// <summary>
    /// The normalized phase with 3 decimals ("= 90.000°", "= 1.571 rad"), or an empty string
    /// when it equals the shown value after rounding, or when the phase field has an error.
    /// </summary>
    public string PhaseHint
    {
        get
        {
            if (HasErrorsFor(nameof(PhaseText)))
            {
                return string.Empty;
            }

            var angle = PhaseAngle;
            var normalized = _isPhaseInRadians ? angle.Radians : angle.Degrees;

            // Rounded values are compared, never raw doubles: a unit round trip can turn 90 into 90.00000000000001.
            // -0 and 0 compare equal, so "-0" shows no hint.
            if (Round3(normalized) == Round3(ShownPhaseValue))
            {
                return string.Empty;
            }

            var number = normalized.ToString("F3", CultureInfo.InvariantCulture);
            return _isPhaseInRadians ? $"= {number} rad" : $"= {number}°";
        }
    }

    /// <summary>Removes this card.</summary>
    public RelayCommand RemoveCommand { get; }

    /// <summary>The last valid phase as an angle, built in the unit it was entered in.</summary>
    private Angle PhaseAngle =>
        _isPhaseValueInRadians ? Angle.FromRadians(_phaseValue) : Angle.FromDegrees(_phaseValue);

    /// <summary>The last valid phase in the selected unit, not normalized.</summary>
    private double ShownPhaseValue => _isPhaseInRadians == _isPhaseValueInRadians
        ? _phaseValue
        : ConvertPhase(_phaseValue, toRadians: _isPhaseInRadians);

    /// <summary>Returns the sine wave of this card, or null while any field has an error.</summary>
    public SineComponent? ToComponent() =>
        HasErrors ? null : new SineComponent(_frequency, _amplitude, PhaseAngle);

    /// <summary>
    /// The card as it should be saved: the texts, the phase as entered with its unit, and the shown unit.
    /// </summary>
    /// <remarks>
    /// While the phase field has an error its text is saved as it is, in the shown unit: the saved state then
    /// differs from a valid one, so the change is noticed.
    /// </remarks>
    public SignalState GetState() =>
        HasErrorsFor(nameof(PhaseText))
            ? new SignalState(_frequencyText, _amplitudeText, _phaseText, _isPhaseInRadians, _isPhaseInRadians)
            : new SignalState(_frequencyText, _amplitudeText, _phaseEnteredText, _isPhaseValueInRadians, _isPhaseInRadians);

    /// <summary>
    /// Fills the card from a saved state: the texts are parsed the normal way (errors are shown),
    /// then the shown phase unit is set. Never raises <see cref="ValueCommitted"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="state"/> is null.</exception>
    public void Restore(SignalState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        _isRestoring = true;
        try
        {
            FrequencyText = state.FrequencyText;
            AmplitudeText = state.AmplitudeText;

            // The phase is entered in its own unit first, then shown in the saved unit, as if the user switched:
            // switching back shows the entered text again.
            _isPhaseInRadians = state.IsPhaseEnteredInRadians;
            PhaseText = state.PhaseText;
            OnPropertyChanged(nameof(IsPhaseInDegrees));
            OnPropertyChanged(nameof(IsPhaseInRadians));
            SetPhaseUnit(state.IsPhaseShownInRadians);
        }
        finally
        {
            _isRestoring = false;
        }
    }

    /// <summary>
    /// Step 1 (<see cref="NumberInput"/>): the text must be a finite number.
    /// Step 2: <paramref name="check"/> (Core) must accept it; the message comes from <see cref="RangeErrorMessages"/>.
    /// Reports the error of <paramref name="propertyName"/> or clears it.
    /// </summary>
    /// <returns>True if the value is valid.</returns>
    private bool TryReadValue(
        string text,
        Func<double, LimitCheck>? check,
        out double value,
        [CallerMemberName] string propertyName = "")
    {
        NumberInput.TryParseNumber(text, out value, out var error);

        if (error is null && check is not null)
        {
            var result = check(value);
            if (!result.IsValid)
            {
                error = RangeErrorMessages.Format(result);
            }
        }

        if (error is not null)
        {
            SetErrors(propertyName, [error]);
            return false;
        }

        ClearErrors(propertyName);
        return true;
    }

    /// <summary>
    /// Changes the phase unit. Setting the unit that is already selected does nothing, so the radio buttons
    /// may write both properties in any order. Never raises <see cref="ValueCommitted"/>: the angle is the same.
    /// </summary>
    private void SetPhaseUnit(bool inRadians)
    {
        if (inRadians == _isPhaseInRadians)
        {
            return;
        }

        _isPhaseInRadians = inRadians;

        // An invalid text stays as it is, with its error; only the unit changes.
        if (!HasErrorsFor(nameof(PhaseText)))
        {
            _phaseText = inRadians == _isPhaseValueInRadians
                ? _phaseEnteredText
                : ShownPhaseValue.ToString("F3", CultureInfo.InvariantCulture);
            OnPropertyChanged(nameof(PhaseText));
        }

        OnPropertyChanged(nameof(IsPhaseInDegrees));
        OnPropertyChanged(nameof(IsPhaseInRadians));
        OnPropertyChanged(nameof(PhaseHint));
    }

    private static double ConvertPhase(double value, bool toRadians) =>
        toRadians ? Angle.DegreesToRadians(value) : Angle.RadiansToDegrees(value);

    private static double Round3(double value) => Math.Round(value, 3, MidpointRounding.AwayFromZero);

    private void OnValueCommitted()
    {
        if (!_isRestoring)
        {
            ValueCommitted?.Invoke(this, EventArgs.Empty);
        }
    }
}
