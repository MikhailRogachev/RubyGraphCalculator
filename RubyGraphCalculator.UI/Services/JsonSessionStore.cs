using System.IO;
using System.Text.Json;
using RubyGraphCalculator.Core.Contracts;

namespace RubyGraphCalculator.UI.Services;

/// <summary>
/// Stores the session as indented camelCase JSON in <c>session.json</c> inside the given folder.
/// <see cref="Save"/> writes a temporary file first and then moves it over <c>session.json</c>,
/// so a crash never leaves half a file.
/// </summary>
public sealed class JsonSessionStore : ISessionStore
{
    private const int SupportedVersion = 1;
    private const string FileName = "session.json";
    private const string TempFileName = "session.json.tmp";

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    private readonly string _folder;
    private readonly string _filePath;

    public JsonSessionStore(string folder)
    {
        ArgumentNullException.ThrowIfNull(folder);

        _folder = folder;
        _filePath = Path.Combine(folder, FileName);
    }

    /// <inheritdoc/>
    public bool Exists => File.Exists(_filePath);

    /// <inheritdoc/>
    public SessionLoadResult Load()
    {
        if (!File.Exists(_filePath))
        {
            return new SessionLoadResult(null, null);
        }

        string text;
        try
        {
            text = File.ReadAllText(_filePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Failed($"The session file cannot be read: {ex.Message}");
        }

        SessionData? data;
        try
        {
            data = JsonSerializer.Deserialize<SessionData>(text, Options);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            return Failed($"The session file is damaged: {ex.Message}");
        }

        var reason = FindProblem(data);

        return reason is null ? new SessionLoadResult(data, null) : Failed(reason);
    }

    /// <inheritdoc/>
    public void Save(SessionData data)
    {
        ArgumentNullException.ThrowIfNull(data);

        Directory.CreateDirectory(_folder);

        var tempPath = Path.Combine(_folder, TempFileName);
        File.WriteAllText(tempPath, JsonSerializer.Serialize(data, Options));
        File.Move(tempPath, _filePath, overwrite: true);
    }

    /// <inheritdoc/>
    public void Delete()
    {
        // File.Delete does nothing when the file is missing, but throws when the folder is missing.
        if (File.Exists(_filePath))
        {
            File.Delete(_filePath);
        }
    }

    private static SessionLoadResult Failed(string error) => new(null, error);

    // Deserializing does not enforce non-nullable members: missing or null values arrive as null.
    private static string? FindProblem(SessionData? data)
    {
        if (data is null)
        {
            return "The session file is empty.";
        }

        if (data.Version != SupportedVersion)
        {
            return $"The session file has an unsupported version: {data.Version}.";
        }

        if (data.SampleRateText is null || data.DurationText is null)
        {
            return "The session file has no sample rate or duration.";
        }

        if (data.Signals is null)
        {
            return "The session file has no signal list.";
        }

        if (data.Signals.Count > SignalLimits.MaxComponents)
        {
            return $"The session file has {data.Signals.Count} signals; at most {SignalLimits.MaxComponents} are allowed.";
        }

        for (var i = 0; i < data.Signals.Count; i++)
        {
            var signal = data.Signals[i];
            if (signal is null
                || signal.FrequencyText is null
                || signal.AmplitudeText is null
                || signal.PhaseText is null)
            {
                return $"Signal {i + 1} in the session file is incomplete.";
            }
        }

        return null;
    }
}
