namespace Gachnang.Core.Context;

/// <summary>Represents a current value from or for a context.</summary>
public interface IContextValue<TValue>
{
    /// <summary>Gets the current value.</summary>
    TValue Current { get; }

    /// <summary>Gets the initial state of the current value.</summary>
    TValue InitialState { get; }

    /// <summary>Changes the current value.</summary>
    /// <returns>A <see cref="IDisposable" /> who when disposed set the values back to the previous ones.</returns>
    IDisposable Change(TValue newValue);
}
