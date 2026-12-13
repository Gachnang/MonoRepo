namespace Gachnang.Core.Context;

/// <summary>Defines a state of a <see cref="ContextValue{TSwitch}" />.</summary>
internal sealed class ContextValueState<TValue>
{
    /// <summary>Creates a new <see cref="ContextSwitchState" /> object.</summary>
    public ContextValueState(TValue value)
    {
        Value = value;
    }

    /// <summary>Gets the value of this state.</summary>
    public TValue Value { get; }
}
