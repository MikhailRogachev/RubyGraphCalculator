using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace RubyGraphCalculator.UI.ViewModels;

/// <summary>Base class of all ViewModels: change notification for bound properties.</summary>
public abstract class ViewModelBase : INotifyPropertyChanged
{
    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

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
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}
