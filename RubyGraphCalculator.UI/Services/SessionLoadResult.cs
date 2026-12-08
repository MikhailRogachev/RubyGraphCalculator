namespace RubyGraphCalculator.UI.Services;

/// <summary>
/// The result of <see cref="ISessionStore.Load"/>: no file → both null; a loaded session → <see cref="Data"/>;
/// an unreadable, broken or unsupported file → <see cref="Error"/>.
/// </summary>
public sealed record SessionLoadResult(SessionData? Data, string? Error);
