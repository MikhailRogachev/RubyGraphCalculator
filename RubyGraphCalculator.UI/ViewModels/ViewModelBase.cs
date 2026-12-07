using System.Collections;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace RubyGraphCalculator.UI.ViewModels;

/// <summary>
/// Base class of all ViewModels: change notification for bound properties
/// and input errors per property.
/// </summary>
public abstract class ViewModelBase : INotifyPropertyChanged, INotifyDataErrorInfo
{
    // Only properties that have errors are stored: an empty list is never kept.
    private readonly Dictionary<string, List<string>> _errors = [];

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <inheritdoc />
    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

    /// <inheritdoc />
    public bool HasErrors => _errors.Count > 0;

    /// <summary>
    /// Returns the errors of <paramref name="propertyName"/>; an empty sequence if it has none, never null.
    /// </summary>
    /// <param name="propertyName">Property name.</param>
    /// <returns>Error messages of the property.</returns>
    public IEnumerable GetErrors(string? propertyName)
    {
        if (string.IsNullOrEmpty(propertyName) || !_errors.TryGetValue(propertyName, out var errors))
        {
            return Array.Empty<string>();
        }

        // A copy: the caller cannot change the stored errors.
        return errors.ToArray();
    }

    /// <summary>
    /// Sets <paramref name="field"/> to <paramref name="value"/> and raises <see cref="PropertyChanged"/>
    /// if the value is different.
    /// </summary>
    /// <param name="field">Backing field of the property.</param>
    /// <param name="value">New value.</param>
    /// <param name="propertyName">Property name; filled in by the compiler.</param>
    /// <returns>True if the value changed, false if it was the same.</returns>
    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        // Stored before the event: a binding reads the property when the event arrives.
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    /// <summary>
    /// Raises <see cref="PropertyChanged"/> for <paramref name="propertyName"/>: for computed properties,
    /// and when a setter stores a different value than the View sent.
    /// </summary>
    /// <param name="propertyName">Property name; filled in by the compiler.</param>
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    /// <summary>
    /// Stores the text of an input field; an empty field becomes "0". Raises PropertyChanged also when the stored
    /// text equals the old one but differs from what the View sent, so the text box shows "0".
    /// </summary>
    /// <param name="field">Backing field of the text property.</param>
    /// <param name="value">The text the View sent.</param>
    /// <param name="propertyName">Property name; filled in by the compiler.</param>
    /// <returns>The stored text.</returns>
    protected string SetInputText(ref string field, string? value, [CallerMemberName] string? propertyName = null)
    {
        var text = string.IsNullOrWhiteSpace(value) ? "0" : value;

        if (!SetProperty(ref field, text, propertyName) && text != value)
        {
            OnPropertyChanged(propertyName);
        }

        return text;
    }

    /// <summary>Returns true if <paramref name="propertyName"/> has errors.</summary>
    /// <param name="propertyName">Property name.</param>
    /// <returns>True if the property has at least one error.</returns>
    protected bool HasErrorsFor(string propertyName) => _errors.ContainsKey(propertyName);

    /// <summary>
    /// Replaces the errors of <paramref name="propertyName"/> and raises <see cref="ErrorsChanged"/>.
    /// An empty list works like <see cref="ClearErrors"/>.
    /// </summary>
    /// <param name="propertyName">Property name.</param>
    /// <param name="errors">Error messages to show under the field.</param>
    protected void SetErrors(string propertyName, IEnumerable<string> errors)
    {
        var list = errors.ToList();
        if (list.Count == 0)
        {
            ClearErrors(propertyName);
            return;
        }

        // Stored before the event: a binding reads GetErrors when the event arrives.
        _errors[propertyName] = list;
        ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(propertyName));
    }

    /// <summary>
    /// Removes the errors of <paramref name="propertyName"/> and raises <see cref="ErrorsChanged"/>
    /// if it had any.
    /// </summary>
    /// <param name="propertyName">Property name.</param>
    protected void ClearErrors(string propertyName)
    {
        if (_errors.Remove(propertyName))
        {
            ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(propertyName));
        }
    }
}
