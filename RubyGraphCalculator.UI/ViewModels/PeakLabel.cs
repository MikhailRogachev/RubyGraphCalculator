namespace RubyGraphCalculator.UI.ViewModels;

/// <summary>A label of a spectrum peak.</summary>
/// <param name="Frequency">Frequency of the peak in Hz: where the label is placed.</param>
/// <param name="Amplitude">Amplitude of the peak: where the label is placed.</param>
/// <param name="Text">"&lt;frequency&gt; Hz · &lt;amplitude&gt;", both formatted with "0.###".</param>
/// <param name="Number">
/// 1 … 4 in the order of the peaks, largest first: shown above the peak on the chart, while the header lists
/// "Number: Text".
/// </param>
public sealed record PeakLabel(double Frequency, double Amplitude, string Text, int Number);
