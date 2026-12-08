using System.ComponentModel;
using System.Windows;
using RubyGraphCalculator.UI.ViewModels;

namespace RubyGraphCalculator.UI.Behaviors;

/// <summary>
/// <c>WindowClosing.Guard="True"</c> on a window asks its <see cref="ICloseGuard"/> DataContext before closing:
/// if <see cref="ICloseGuard.CanClose"/> returns false, the window stays open. Dialogs shown by the guard are modal,
/// so the answer is known before the window decides to close.
/// </summary>
public static class WindowClosing
{
    /// <summary>Whether the window asks its DataContext before closing.</summary>
    public static readonly DependencyProperty GuardProperty = DependencyProperty.RegisterAttached(
        "Guard",
        typeof(bool),
        typeof(WindowClosing),
        new PropertyMetadata(false, OnGuardChanged));

    /// <summary>Gets whether the window asks its DataContext before closing.</summary>
    public static bool GetGuard(DependencyObject element) => (bool)element.GetValue(GuardProperty);

    /// <summary>Sets whether the window asks its DataContext before closing.</summary>
    public static void SetGuard(DependencyObject element, bool value) => element.SetValue(GuardProperty, value);

    private static void OnGuardChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not Window window)
        {
            return;
        }

        // Removed first, so the handler is never attached twice.
        window.Closing -= OnClosing;
        if (e.NewValue is true)
        {
            window.Closing += OnClosing;
        }
    }

    private static void OnClosing(object? sender, CancelEventArgs e)
    {
        if (sender is Window { DataContext: ICloseGuard guard } && !guard.CanClose())
        {
            e.Cancel = true;
        }
    }
}
