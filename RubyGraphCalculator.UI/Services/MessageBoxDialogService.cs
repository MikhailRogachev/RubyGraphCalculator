using System.Windows;

namespace RubyGraphCalculator.UI.Services;

/// <summary>
/// Shows messages and questions with <see cref="MessageBox"/>, owned by the main window when there is one.
/// </summary>
public sealed class MessageBoxDialogService : IDialogService
{
    private const string Caption = "RubyGraphCalculator";

    /// <inheritdoc/>
    /// <remarks>Closing the box with ✕ counts as <see cref="DialogAnswer.Cancel"/>.</remarks>
    public DialogAnswer Ask(string message, DialogButtons buttons)
    {
        var boxButtons = buttons switch
        {
            DialogButtons.OkCancel => MessageBoxButton.OKCancel,
            DialogButtons.YesNoCancel => MessageBoxButton.YesNoCancel,
            _ => throw new ArgumentOutOfRangeException(nameof(buttons), buttons, "Unknown buttons."),
        };

        var result = ShowBox(message, boxButtons, MessageBoxImage.Question);

        return result switch
        {
            MessageBoxResult.OK => DialogAnswer.Ok,
            MessageBoxResult.Yes => DialogAnswer.Yes,
            MessageBoxResult.No => DialogAnswer.No,
            _ => DialogAnswer.Cancel,
        };
    }

    /// <inheritdoc/>
    public void Show(string message) => ShowBox(message, MessageBoxButton.OK, MessageBoxImage.Information);

    private static MessageBoxResult ShowBox(string message, MessageBoxButton buttons, MessageBoxImage image)
    {
        var owner = Application.Current?.MainWindow;

        return owner is null
            ? MessageBox.Show(message, Caption, buttons, image)
            : MessageBox.Show(owner, message, Caption, buttons, image);
    }
}
