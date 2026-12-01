namespace RubyGraphCalculator.Core.Contracts;

/// <summary>Limits of the input values. All bounds are inclusive.</summary>
public static class SignalLimits
{
    /// <summary>Lowest signal frequency in Hz.</summary>
    public const double MinFrequency = 40.0;

    /// <summary>Highest signal frequency in Hz.</summary>
    public const double MaxFrequency = 30_000.0;

    /// <summary>Smallest amplitude.</summary>
    public const double MinAmplitude = 0.1;

    /// <summary>Largest amplitude.</summary>
    public const double MaxAmplitude = 5.0;

    /// <summary>Lowest sample rate in Hz.</summary>
    public const int MinSampleRate = 1_000;

    /// <summary>Highest sample rate in Hz.</summary>
    public const int MaxSampleRate = 192_000;

    /// <summary>Shortest signal duration in seconds.</summary>
    public const double MinDuration = 0.1;

    /// <summary>Longest signal duration in seconds.</summary>
    public const double MaxDuration = 20.0;

    /// <summary>Smallest number of components in a sum of sine waves.</summary>
    public const int MinComponents = 1;

    /// <summary>Largest number of components in a sum of sine waves.</summary>
    public const int MaxComponents = 4;
}
