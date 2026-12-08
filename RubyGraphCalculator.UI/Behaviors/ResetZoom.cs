using System.Windows;
using System.Windows.Controls.Primitives;
using ScottPlot.WPF;

namespace RubyGraphCalculator.UI.Behaviors;

/// <summary>
/// "Reset zoom": a button with <c>ResetZoom.Plot="{Binding ElementName=SumPlot}"</c> returns that plot to its
/// initial view on click. The initial view is not "fit all data": the chart behaviors
/// (<see cref="SumChart"/>, <see cref="SpectrumChart"/>) store it on the plot when they draw new data.
/// </summary>
public static class ResetZoom
{
    /// <summary>The plot the button resets.</summary>
    public static readonly DependencyProperty PlotProperty = DependencyProperty.RegisterAttached(
        "Plot",
        typeof(WpfPlot),
        typeof(ResetZoom),
        new PropertyMetadata(null, OnPlotChanged));

    // The initial view of a plot, set by the chart behaviors; null while the plot shows no data.
    private static readonly DependencyProperty InitialViewProperty = DependencyProperty.RegisterAttached(
        "InitialView",
        typeof(PlotView),
        typeof(ResetZoom),
        new PropertyMetadata(null));

    /// <summary>Gets the plot the button resets.</summary>
    public static WpfPlot? GetPlot(DependencyObject element) => (WpfPlot?)element.GetValue(PlotProperty);

    /// <summary>Sets the plot the button resets.</summary>
    public static void SetPlot(DependencyObject element, WpfPlot? value) => element.SetValue(PlotProperty, value);

    /// <summary>
    /// Stores the initial view of <paramref name="plot"/> and shows it. Does not refresh: the caller refreshes once
    /// after drawing. Null means the plot shows no data; the button then does nothing.
    /// </summary>
    internal static void ApplyInitialView(WpfPlot plot, PlotView? view)
    {
        plot.SetValue(InitialViewProperty, view);
        if (view is not null)
        {
            SetLimits(plot, view);
        }
    }

    private static void SetLimits(WpfPlot plot, PlotView view) =>
        plot.Plot.Axes.SetLimits(view.Left, view.Right, view.Bottom, view.Top);

    private static void OnPlotChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not ButtonBase button)
        {
            return;
        }

        // Removed first, so the handler is never attached twice.
        button.Click -= OnClick;
        if (e.NewValue is not null)
        {
            button.Click += OnClick;
        }
    }

    private static void OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is not DependencyObject button
            || GetPlot(button) is not { } plot
            || plot.GetValue(InitialViewProperty) is not PlotView view)
        {
            return;
        }

        SetLimits(plot, view);
        plot.Refresh();
    }
}
