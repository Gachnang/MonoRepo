using System.Diagnostics;
using Gachnang.Core.Disposables;

namespace Gachnang.Core.Context;

/// <summary>Defines a switch from or for a context.
///     <para>Allows to enable or disable a function.</para>
/// </summary>
/// <typeparam name="TSwitch">The type of the switch.</typeparam>
[DebuggerDisplay("ContextSwitch {ContextSwitchName} IsEnabled = {IsEnabled}")]
public sealed class ContextSwitch<TSwitch> : IContextSwitch<TSwitch>
    where TSwitch : class
{
    private readonly AsyncLocal<ContextSwitchState> _switch;

    /// <summary>Creates a new <see cref="ContextSwitch{TSwitch}" /> object.</summary>
    public ContextSwitch(bool initialState)
    {
        InitialState = initialState;

        // setting the initial state here may not work, because of AsyncLocal 
        // when creating this instance, we could be in an async context and therefore the initial state will be lost
        _switch = new() { Value = new(initialState) };
    }

    /// <summary>Gets the name of the context switch.</summary>
#pragma warning disable CA1822 // Mark members as static - Generic static members are worse than non-static members
    public string ContextSwitchName => typeof(TSwitch).Name;
#pragma warning restore CA1822

    /// <inheritdoc />
    public bool InitialState { get; }

    /// <inheritdoc />
    public bool IsEnabled => _switch.Value?.IsEnabled ?? InitialState;

    /// <inheritdoc />
    public IDisposable Enable()
    {
        if (IsEnabled)
        {
            return DisposeAction.Empty;
        }

        _switch.Value = new(true);
        return new DisposeAction(() => Disable());
    }

    /// <inheritdoc />
    public IDisposable Disable()
    {
        if (!IsEnabled)
        {
            return DisposeAction.Empty;
        }

        _switch.Value = new(false);
        return new DisposeAction(() => Enable());
    }
}
