namespace RubyGraphCalculator.UI.Services;

/// <summary>
/// The saved parameters of the window: field texts as typed, not numbers, so that after loading
/// the window looks exactly as when it was saved.
/// </summary>
public sealed record SessionData(
    int Version,
    string SampleRateText,
    string DurationText,
    IReadOnlyList<SignalState> Signals);
