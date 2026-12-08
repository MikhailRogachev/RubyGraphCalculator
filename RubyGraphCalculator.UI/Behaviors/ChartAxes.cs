using System.Globalization;
using System.Windows;
using ScottPlot;
using ScottPlot.TickGenerators;
using ScottPlot.WPF;

namespace RubyGraphCalculator.UI.Behaviors;

/// <summary>
/// Axis setup of a <see cref="WpfPlot"/> in XAML: <c>ChartAxes.XLabel="Time, s"</c>, <c>ChartAxes.YLabel="Value"</c>.
/// Set once, so the labels show on empty charts too (<c>Plot.Clear()</c> keeps them).
/// </summary>
/// <remarks>
/// Each axis that gets a label also gets tick labels "0.###" with <see cref="CultureInfo.InvariantCulture"/>:
/// the ScottPlot default follows the Windows settings ("4,800" or "4.800" instead of "4800").
/// </remarks>
public static class ChartAxes
{
    // All significant decimals, never an exponent: a time axis of 5 periods at 30 kHz has ticks like 0.00002 s.
    // "0.###" would round them to "0" or repeat the same label ("0.001" for 0.0005 and 0.001).
    private const string TickFormat = "0.##########";

    /// <summary>The label of the bottom axis.</summary>
    public static readonly DependencyProperty XLabelProperty = DependencyProperty.RegisterAttached(
        "XLabel",
        typeof(string),
        typeof(ChartAxes),
        new PropertyMetadata(null, OnXLabelChanged));

    /// <summary>The label of the left axis.</summary>
    public static readonly DependencyProperty YLabelProperty = DependencyProperty.RegisterAttached(
        "YLabel",
        typeof(string),
        typeof(ChartAxes),
        new PropertyMetadata(null, OnYLabelChanged));

    /// <summary>Gets the label of the bottom axis.</summary>
    public static string? GetXLabel(DependencyObject element) => (string?)element.GetValue(XLabelProperty);

    /// <summary>Sets the label of the bottom axis.</summary>
    public static void SetXLabel(DependencyObject element, string? value) => element.SetValue(XLabelProperty, value);

    /// <summary>Gets the label of the left axis.</summary>
    public static string? GetYLabel(DependencyObject element) => (string?)element.GetValue(YLabelProperty);

    /// <summary>Sets the label of the left axis.</summary>
    public static void SetYLabel(DependencyObject element, string? value) => element.SetValue(YLabelProperty, value);

    private static void OnXLabelChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not WpfPlot plotControl)
        {
            return;
        }

        plotControl.Plot.XLabel((string?)e.NewValue ?? string.Empty);
        UseInvariantTickLabels(plotControl.Plot.Axes.Bottom);
        plotControl.Refresh();
    }

    private static void OnYLabelChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not WpfPlot plotControl)
        {
            return;
        }

        plotControl.Plot.YLabel((string?)e.NewValue ?? string.Empty);
        UseInvariantTickLabels(plotControl.Plot.Axes.Left);
        plotControl.Refresh();
    }

    private static void UseInvariantTickLabels(IAxis axis) =>
        axis.TickGenerator = new NumericAutomatic
        {
            LabelFormatter = value => value.ToString(TickFormat, CultureInfo.InvariantCulture),
        };
}
