namespace Gachnang.Core.Context;

/// <summary>Defines a state of a <see cref="ContextSwitch{TSwitch}" />.</summary>
internal sealed class ContextSwitchState
{
    /// <summary>Creates a new <see cref="ContextSwitchState" /> object.</summary>
    public ContextSwitchState(bool isEnabled)
    {
        IsEnabled = isEnabled;
    }

    /// <summary>Gets a value indicating whether the switch is enabled.</summary>
    public bool IsEnabled { get; }
}
