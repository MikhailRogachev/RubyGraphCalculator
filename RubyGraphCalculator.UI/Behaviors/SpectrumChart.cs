using System.Globalization;
using System.Windows;
using RubyGraphCalculator.UI.ViewModels;
using ScottPlot;
using ScottPlot.WPF;

namespace RubyGraphCalculator.UI.Behaviors;

/// <summary>
/// Draws the spectrum: <c>SpectrumChart.Data="{Binding Charts}"</c> on a <see cref="WpfPlot"/>.
/// A Signal plot with <c>Period</c> = the spectrum step and the built-in markers when zoomed in, plus the number
/// of each peak label just above its point. Initial view X 0 … Nyquist, Y 0 … largest amplitude × 1.1
/// (0 … 1 if all are 0).
/// </summary>
/// <remarks>
/// Not <c>Lollipop</c>: up to 2 million points, one line each, would make zoom and pan slow.
/// </remarks>
public static class SpectrumChart
{
    // A small margin above the largest peak.
    private const double YMargin = 1.1;

    // The Y range when all amplitudes are 0: a range of 0 … 0 cannot be shown.
    private const double EmptySpectrumTop = 1.0;

    /// <summary>The chart data to draw; null means an empty plot.</summary>
    public static readonly DependencyProperty DataProperty = DependencyProperty.RegisterAttached(
        "Data",
        typeof(ChartData),
        typeof(SpectrumChart),
        new PropertyMetadata(null, OnDataChanged));

    /// <summary>Gets the chart data drawn on the plot.</summary>
    public static ChartData? GetData(DependencyObject element) => (ChartData?)element.GetValue(DataProperty);

    /// <summary>Sets the chart data to draw on the plot.</summary>
    public static void SetData(DependencyObject element, ChartData? value) => element.SetValue(DataProperty, value);

    private static void OnDataChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not WpfPlot plotControl)
        {
            return;
        }

        var plot = plotControl.Plot;
        plot.Clear();

        if (e.NewValue is not ChartData data)
        {
            ResetZoom.ApplyInitialView(plotControl, null);
            plotControl.Refresh();
            return;
        }

        var frequencies = data.SpectrumFrequencies;
        var amplitudes = data.SpectrumAmplitudes;

        // The spectrum points are evenly spaced from 0 Hz: the period is the distance between two neighbours.
        // The FFT always returns at least 2 points.
        var step = frequencies[1] - frequencies[0];
        // The built-in markers show each point when zoomed in (Signal.MaximumMarkerSize, 4 px by default).
        plot.Add.Signal(amplitudes, step);

        // Only the number: full texts overlap when peaks are close. The header lists "1: <Text>" for each.
        foreach (var peak in data.Peaks)
        {
            // LowerCenter: the bottom edge of the text sits on the point, so the text is just above it.
            var number = peak.Number.ToString(CultureInfo.InvariantCulture);
            var text = plot.Add.Text(number, peak.Frequency, peak.Amplitude);
            text.Alignment = Alignment.LowerCenter;
        }

        var largest = amplitudes.Max();
        var top = largest > 0 ? largest * YMargin : EmptySpectrumTop;
        ResetZoom.ApplyInitialView(plotControl, new PlotView(0, frequencies[^1], 0, top));
        plotControl.Refresh();
    }
}
