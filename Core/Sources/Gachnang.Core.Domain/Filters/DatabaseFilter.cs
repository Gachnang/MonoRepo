using Gachnang.Core.Context;

namespace Gachnang.Core.Filters;

/// <summary>Defines a abstract filter for Database queries.</summary>
public abstract class DatabaseFilter<TInterface> : IDatabaseFilter
    where TInterface : class, IDatabaseFilter
{
    /// <summary>Initializes a new instance of the <see cref="DatabaseFilter{TEntity}" /> class.</summary>
    /// <param name="contextSwitch">The context switch to determine if the filter is enabled.</param>
    protected DatabaseFilter(IContextSwitch<TInterface> contextSwitch)
    {
        ContextSwitch = contextSwitch;
    }

    /// <summary>Gets the context switch to determine if the filter is enabled.</summary>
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
