namespace RubyGraphCalculator.UI.Behaviors;

/// <summary>Axis limits of a plot view, in data units: the initial view that "Reset zoom" restores.</summary>
internal sealed record PlotView(double Left, double Right, double Bottom, double Top);
