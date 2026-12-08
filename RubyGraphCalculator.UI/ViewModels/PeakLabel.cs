namespace RubyGraphCalculator.UI.ViewModels;

/// <summary>A label of a spectrum peak.</summary>
/// <param name="Frequency">Frequency of the peak in Hz: where the label is placed.</param>
/// <param name="Amplitude">Amplitude of the peak: where the label is placed.</param>
/// <param name="Text">"&lt;frequency&gt; Hz · &lt;amplitude&gt;", both formatted with "0.###".</param>
public sealed record PeakLabel(double Frequency, double Amplitude, string Text);
