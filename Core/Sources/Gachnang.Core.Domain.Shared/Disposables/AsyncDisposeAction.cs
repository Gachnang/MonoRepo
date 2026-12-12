namespace Gachnang.Core.Disposables;

/// <summary>This class can be used to provide an async action when Dispose method is called.
///     <para>Because of creating context by Linq use the version with parameters when needed.</para>
/// </summary>
public sealed class AsyncDisposeAction : IAsyncDisposable
{
    /// <summary>Gets an empty <see cref="AsyncDisposeAction" /> object.</summary>
    public static readonly AsyncDisposeAction Empty = new();

    private readonly Func<ValueTask>? _action;

    /// <summary>Creates a new <see cref="DisposeAction" /> object.</summary>
    /// <param name="action">Action to be executed when this object is disposed.</param>
    public AsyncDisposeAction(Func<ValueTask>? action = null)
    {
        _action = action;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_action == null)
        {
            return;
        }

        await _action.Invoke();
    }
}

/// <summary>This class can be used to provide an async action when Dispose method is called.
///     <typeparam name="T">The type of the parameter of the action.</typeparam>
/// </summary>
public sealed class AsyncDisposeAction<T> : IAsyncDisposable
{
    private readonly Func<T, ValueTask> _action;

    private readonly T _parameter;

    /// <summary>Creates a new <see cref="DisposeAction" /> object.</summary>
    /// <param name="action">Action to be executed when this object is disposed.</param>
    /// <param name="parameter">The parameter of the action.</param>
    public AsyncDisposeAction(Func<T, ValueTask> action, T parameter)
    {
        _action = action;
        _parameter = parameter;
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        return _action(_parameter);
    }
}

/// <summary>This class can be used to provide an async action when Dispose method is called.
///     <typeparam name="T1">The type of the first parameter of the action.</typeparam>
///     <typeparam name="T2">The type of the second parameter of the action.</typeparam>
/// </summary>
public sealed class AsyncDisposeAction<T1, T2> : IAsyncDisposable
{
    private readonly Func<T1, T2, ValueTask> _action;

    private readonly T1 _parameter1;
    private readonly T2 _parameter2;

    /// <summary>Creates a new <see cref="DisposeAction" /> object.</summary>
    /// <param name="action">Action to be executed when this object is disposed.</param>
    /// <param name="parameter1">The first parameter of the action.</param>
    /// <param name="parameter2">The second parameter of the action.</param>
    public AsyncDisposeAction(Func<T1, T2, ValueTask> action, T1 parameter1, T2 parameter2)
    {
        _action = action;
        _parameter1 = parameter1;
        _parameter2 = parameter2;
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        return _action(_parameter1, _parameter2);
    }
}

/// <summary>This class can be used to provide an async action when Dispose method is called.
///     <typeparam name="T1">The type of the first parameter of the action.</typeparam>
///     <typeparam name="T2">The type of the second parameter of the action.</typeparam>
///     <typeparam name="T3">The type of the third parameter of the action.</typeparam>
/// </summary>
public sealed class AsyncDisposeAction<T1, T2, T3> : IAsyncDisposable
{
    private readonly Func<T1, T2, T3, ValueTask> _action;

    private readonly T1 _parameter1;
    private readonly T2 _parameter2;
    private readonly T3 _parameter3;

    /// <summary>Creates a new <see cref="DisposeAction" /> object.</summary>
    /// <param name="action">Action to be executed when this object is disposed.</param>
    /// <param name="parameter1">The first parameter of the action.</param>
    /// <param name="parameter2">The second parameter of the action.</param>
    /// <param name="parameter3">The third parameter of the action.</param>
    public AsyncDisposeAction(Func<T1, T2, T3, ValueTask> action, T1 parameter1, T2 parameter2, T3 parameter3)
    {
        _action = action;
        _parameter1 = parameter1;
        _parameter2 = parameter2;
        _parameter3 = parameter3;
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        return _action(_parameter1, _parameter2, _parameter3);
    }
}
