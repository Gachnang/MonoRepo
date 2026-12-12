using Gachnang.Core.Context;

namespace Gachnang.Core.Triggers;

/// <summary>Defines the abstract trigger for database saves.
///     <para>Is just a proxy to the <see cref="IContextSwitch" />.</para>
/// </summary>
public abstract class DatabaseTrigger<TInterface> : IDatabaseTrigger
    where TInterface : class, IDatabaseTrigger
{
    /// <summary>Initializes a new instance of the <see cref="DatabaseTrigger{TContextSwitch}" /> class.</summary>
    /// <param name="contextSwitch"></param>
    protected DatabaseTrigger(IContextSwitch<TInterface> contextSwitch)
    {
        ContextSwitch = contextSwitch;
    }

    /// <summary>Gets the context switch to determine if trigger is enabled.</summary>
    private IContextSwitch ContextSwitch { get; }

    /// <inheritdoc />
    public bool IsEnabled => ContextSwitch.IsEnabled;

    /// <inheritdoc />
    public bool InitialState => ContextSwitch.InitialState;

    /// <inheritdoc />
    public IDisposable Enable()
    {
        return ContextSwitch.Enable();
    }

    /// <inheritdoc />
    public IDisposable Disable()
    {
        return ContextSwitch.Disable();
    }
}
