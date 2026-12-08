using System.Windows;
using RubyGraphCalculator.UI.ViewModels;
using ScottPlot.WPF;

namespace RubyGraphCalculator.UI.Behaviors;

/// <summary>
/// Draws the sum of the signals: <c>SumChart.Data="{Binding Charts}"</c> on a <see cref="WpfPlot"/>.
/// A Signal plot with <c>Period</c> = 1 / sample rate; initial view X 0 … InitialSpan, Y ±SumLimit × 1.05.
/// </summary>
public static class SumChart
{
    // A small margin, so the largest values do not touch the plot edge.
    private const double YMargin = 1.05;

    /// <summary>The chart data to draw; null means an empty plot.</summary>
    public static readonly DependencyProperty DataProperty = DependencyProperty.RegisterAttached(
        "Data",
        typeof(ChartData),
        typeof(SumChart),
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

        // Signal, not Scatter: up to 3.84 million evenly spaced samples.
        plot.Add.Signal(data.SumValues, 1.0 / data.SampleRate);

        var limit = data.SumLimit * YMargin;
        ResetZoom.ApplyInitialView(plotControl, new PlotView(0, data.InitialSpan, -limit, limit));
        plotControl.Refresh();
    }
}
