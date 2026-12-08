namespace RubyGraphCalculator.UI.Services;

/// <summary>
/// Shows messages and asks questions, so that ViewModels never open windows themselves.
/// </summary>
public interface IDialogService
{
    /// <summary>Asks a question and returns the chosen button.</summary>
    DialogAnswer Ask(string message, DialogButtons buttons);

    /// <summary>Shows a message with an OK button.</summary>
    void Show(string message);
}
