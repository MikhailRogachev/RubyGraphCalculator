namespace RubyGraphCalculator.UI.Services;

/// <summary>
/// One signal card: the texts as typed, the unit the phase was entered in and the unit it is shown in.
/// </summary>
public sealed record SignalState(
    string FrequencyText,
    string AmplitudeText,
    string PhaseText,
    bool IsPhaseEnteredInRadians,
    bool IsPhaseShownInRadians);
