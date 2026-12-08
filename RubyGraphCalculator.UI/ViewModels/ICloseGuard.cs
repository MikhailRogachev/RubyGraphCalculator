namespace RubyGraphCalculator.UI.ViewModels;

/// <summary>
/// A ViewModel that decides whether its window may close (see <c>Behaviors/WindowClosing</c>).
/// </summary>
public interface ICloseGuard
{
    /// <summary>Called when the window is closing; may ask the user.</summary>
    /// <returns>True if the window may close.</returns>
    bool CanClose();
}
