namespace RubyGraphCalculator.Core.Contracts;

/// <summary>The input value that <see cref="SignalValidator"/> checked.</summary>
public enum SignalQuantity
{
    /// <summary>Signal frequency in Hz.</summary>
    Frequency,

    /// <summary>Signal amplitude.</summary>
    Amplitude,

    /// <summary>Sample rate in Hz.</summary>
    SampleRate,

    /// <summary>Signal duration in seconds.</summary>
    Duration,

    /// <summary>Number of components in a sum of sine waves.</summary>
    ComponentCount,
}
