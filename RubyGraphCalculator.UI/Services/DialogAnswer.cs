namespace RubyGraphCalculator.UI.Services;

/// <summary>The button the user chose in <see cref="IDialogService.Ask"/>.</summary>
public enum DialogAnswer
{
    /// <summary>OK.</summary>
    Ok,

    /// <summary>Yes.</summary>
    Yes,

    /// <summary>No.</summary>
    No,

    /// <summary>Cancel, or the dialog was closed.</summary>
    Cancel,
}
