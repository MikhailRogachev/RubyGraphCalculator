namespace RubyGraphCalculator.UI.Services;

/// <summary>
/// Keeps the single saved session.
/// </summary>
public interface ISessionStore
{
    /// <summary>
    /// Gets a value indicating whether a saved session file exists.
    /// </summary>
    bool Exists { get; }

    /// <summary>
    /// Reads the saved session. Never throws: errors are returned in <see cref="SessionLoadResult.Error"/>.
    /// </summary>
    SessionLoadResult Load();

    /// <summary>
    /// Saves the session, replacing the previous one.
    /// May throw <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/>.
    /// </summary>
    void Save(SessionData data);

    /// <summary>
    /// Deletes the saved session; does nothing when there is none.
    /// May throw <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/>.
    /// </summary>
    void Delete();
}
