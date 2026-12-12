using System.Diagnostics;
using Gachnang.Core.Disposables;

namespace Gachnang.Core.Context;

/// <summary>Defines the current value.</summary>
[DebuggerDisplay("ContextValue {ContextValueName} Current = {Current}")]
public sealed class ContextValue<TValue> : IContextValue<TValue>
{
    private readonly AsyncLocal<ContextValueState<TValue>> _value;

    /// <summary>Creates a new <see cref="ContextValue{TValue}" /> object.</summary>
    public ContextValue(TValue initialState)
    {
        InitialState = initialState;

        _value = new() { Value = new(initialState) };
    }

    /// <summary>Gets the name of the context value.</summary>
#pragma warning disable CA1822 // Mark members as static - Generic static members are worse than non-static members
    public string ContextValueName => typeof(TValue).Name;
#pragma warning restore CA1822

    /// <inheritdoc />
    public TValue InitialState { get; }

    /// <inheritdoc />
    public TValue Current => _value.Value == null ? InitialState : _value.Value.Value;

    /// <inheritdoc />
    public IDisposable Change(TValue newValue)
    {
        if (ReferenceEquals(newValue, Current))
        {
            return DisposeAction.Empty;
        }

        TValue oldCurrent = Current;

        _value.Value = new(newValue);
        return new DisposeAction<ContextValue<TValue>, TValue>(
            static (contextValue, value) => contextValue._value.Value = new(value),
            this,
            oldCurrent);
    }
}
