namespace Gachnang.Core.Disposables;

/// <summary>This class can be used to provide an action when Dispose method is called.
///     <para>Because of creating context by Linq use the version with parameters when needed.</para>
/// </summary>
public sealed class DisposeAction : IDisposable
{
    /// <summary>Gets an empty <see cref="DisposeAction" /> object.</summary>
    public static readonly DisposeAction Empty = new();

    private readonly Action? _action;

    /// <summary>Creates a new <see cref="DisposeAction" /> object.</summary>
    /// <param name="action">Action to be executed when this object is disposed.</param>
    public DisposeAction(Action? action = null)
    {
        _action = action;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _action?.Invoke();
    }
}

/// <summary>This class can be used to provide an action when Dispose method is called.
///     <typeparam name="T">The type of the parameter of the action.</typeparam>
/// </summary>
public sealed class DisposeAction<T> : IDisposable
{
    private readonly Action<T> _action;

    private readonly T _parameter;

    /// <summary>Creates a new <see cref="DisposeAction" /> object.</summary>
    /// <param name="action">Action to be executed when this object is disposed.</param>
    /// <param name="parameter">The parameter of the action.</param>
    public DisposeAction(Action<T> action, T parameter)
    {
        _action = action;
        _parameter = parameter;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _action(_parameter);
    }
}

/// <summary>This class can be used to provide an action when Dispose method is called.
///     <typeparam name="T1">The type of the first parameter of the action.</typeparam>
///     <typeparam name="T2">The type of the second parameter of the action.</typeparam>
/// </summary>
public sealed class DisposeAction<T1, T2> : IDisposable
{
    private readonly Action<T1, T2> _action;

    private readonly T1 _parameter1;
    private readonly T2 _parameter2;

    /// <summary>Creates a new <see cref="DisposeAction" /> object.</summary>
    /// <param name="action">Action to be executed when this object is disposed.</param>
    /// <param name="parameter1">The first parameter of the action.</param>
    /// <param name="parameter2">The second parameter of the action.</param>
    public DisposeAction(Action<T1, T2> action, T1 parameter1, T2 parameter2)
    {
        _action = action;
        _parameter1 = parameter1;
        _parameter2 = parameter2;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _action(_parameter1, _parameter2);
    }
}

/// <summary>This class can be used to provide an action when Dispose method is called.
///     <typeparam name="T1">The type of the first parameter of the action.</typeparam>
///     <typeparam name="T2">The type of the second parameter of the action.</typeparam>
///     <typeparam name="T3">The type of the third parameter of the action.</typeparam>
/// </summary>
public sealed class DisposeAction<T1, T2, T3> : IDisposable
{
    private readonly Action<T1, T2, T3> _action;

    private readonly T1 _parameter1;
    private readonly T2 _parameter2;
    private readonly T3 _parameter3;

    /// <summary>Creates a new <see cref="DisposeAction" /> object.</summary>
    /// <param name="action">Action to be executed when this object is disposed.</param>
    /// <param name="parameter1">The first parameter of the action.</param>
    /// <param name="parameter2">The second parameter of the action.</param>
    /// <param name="parameter3">The third parameter of the action.</param>
    public DisposeAction(Action<T1, T2, T3> action, T1 parameter1, T2 parameter2, T3 parameter3)
    {
        _action = action;
        _parameter1 = parameter1;
        _parameter2 = parameter2;
        _parameter3 = parameter3;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _action(_parameter1, _parameter2, _parameter3);
    }
}
