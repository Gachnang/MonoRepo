using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Gachnang.Core.Problems;

namespace Gachnang.Core.Types;

/// <summary>
///     Defines the result of an operation. It is used to return either a successful result or a problem from a function.
///     <para>It makes also sure to handle both cases, successful and faulted.</para>
///     <para>
///         Is based on https://github.com/dotnet/csharplang/blob/main/proposals/TypeUnions.md#result to allow easy
///         replacement when feature is available.
///     </para>
/// </summary>
/// <typeparam name="TValue">The type of the value when the result is successful.</typeparam>
/// <typeparam name="TProblem">The type of the problem when the result is faulted.</typeparam>
[StructLayout(LayoutKind.Sequential)]
public readonly struct Result<TValue, TProblem> : IEqualityComparer<Result<TValue, TProblem>>,
    IEquatable<Result<TValue, TProblem>>,
    IComparable<Result<TValue, TProblem>>
{
    /// <summary>Gets the value of the result if <see cref="IsSuccess" /> is <see langword="true" />.</summary>
    private readonly TValue? _value;

    /// <summary>Gets the problem to the result if <see cref="IsSuccess" /> is <see langword="false" />.</summary>
    private readonly TProblem? _problem;

    /// <summary>Initializes a new instance of a successful <see cref="Result{TValue, TProblem}" />.</summary>
    /// <param name="value">The value to the result.</param>
    public Result(TValue value)
    {
        IsSuccess = true;
        _value = value;
        _problem = default(TProblem?);
    }

    /// <summary>Initializes a new instance of a faulted <see cref="Result{TValue, TProblem}" />.</summary>
    /// <param name="problem">The exception to the result.</param>
    public Result(TProblem problem)
    {
        IsSuccess = false;
        _problem = problem;
        _value = default(TValue?);
    }

    /// <summary>Gets the value indicating whether the result is successful.</summary>
    [MemberNotNullWhen(true, nameof(_value))]
    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(_problem))]
    [MemberNotNullWhen(false, nameof(Problem))]
    public bool IsSuccess { get; }

    /// <summary>Gets the value indicating whether the result is faulted.</summary>
    [MemberNotNullWhen(false, nameof(_value))]
    [MemberNotNullWhen(false, nameof(Value))]
    [MemberNotNullWhen(true, nameof(_problem))]
    [MemberNotNullWhen(true, nameof(Problem))]
    public bool IsFaulted => !IsSuccess;

    /// <summary>Gets the value of the result if <see cref="IsSuccess" /> is <see langword="true" />.</summary>
    /// <exception cref="ProblemException">
    ///     When <see cref="IsSuccess" /> is <see langword="false" /> and
    ///     <typeparamref name="TProblem" /> is of type <see cref="Problems.Problem" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">When <see cref="IsSuccess" /> is <see langword="false" />.</exception>
    public TValue? Value
    {
        get
        {
            if (IsSuccess)
            {
                return _value;
            }

            if (_problem is Exception e)
            {
                throw new InvalidOperationException("The result is faulted.", e);
            }

            if (_problem is Problem problem)
            {
#pragma warning disable S2372 // Exceptions should not be thrown from property getters
                throw new ProblemException(problem);
#pragma warning restore S2372
            }

            throw new InvalidOperationException($"The result is faulted: {Problem}");
        }
    }

    /// <summary>Gets the problem to the result if <see cref="IsSuccess" /> is <see langword="false" />.</summary>
    /// <exception cref="InvalidOperationException">When <see cref="IsSuccess" /> is <see langword="true" />.</exception>
    public TProblem? Problem
    {
        get
        {
            if (IsSuccess)
            {
                throw new InvalidOperationException("The result is successful.");
            }

            return _problem;
        }
    }

    /// <inheritdoc />
    public int CompareTo(Result<TValue, TProblem> other)
    {
        if (IsSuccess == other.IsSuccess)
        {
            return Comparer<TValue>.Default.Compare(_value, other._value);
        }

        return IsSuccess ? 1 : -1;
    }

    /// <inheritdoc />
    public int GetHashCode(Result<TValue, TProblem> obj)
    {
        return HashCode.Combine(obj.IsSuccess, obj._value, obj._problem);
    }

    /// <inheritdoc />
    public bool Equals(Result<TValue, TProblem> x, Result<TValue, TProblem> y)
    {
        return x.IsSuccess == y.IsSuccess &&
            EqualityComparer<TValue?>.Default.Equals(x._value, y._value) &&
            EqualityComparer<TProblem?>.Default.Equals(x._problem, y._problem);
    }

    /// <inheritdoc />
    public bool Equals(Result<TValue, TProblem> other)
    {
        return Equals(this, other);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        return GetHashCode(this);
    }

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        return obj is Result<TValue, TProblem> other && Equals(other);
    }

    /// <summary>Implicitly convert a value to a successful result.</summary>
    /// <param name="value">The value to convert.</param>
    public static implicit operator Result<TValue, TProblem>(TValue value)
    {
        return new(value);
    }

    /// <summary>Implicitly convert a value to a faulted result.</summary>
    /// <param name="problem">The problem to convert.</param>
    public static implicit operator Result<TValue, TProblem>(TProblem problem)
    {
        return new(problem);
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return IsSuccess
            ? $"{nameof(Result<TValue, TProblem>)} Success: {_value?.ToString() ?? "(null)"}"
            : $"{nameof(Result<TValue, TProblem>)} Faulted: {_problem?.ToString() ?? "(null)"}";
    }

    /// <summary>Equality check.</summary>
    public static bool operator ==(Result<TValue, TProblem> left, Result<TValue, TProblem> right)
    {
        return left.Equals(right);
    }

    /// <summary>Inequality check.</summary>
    public static bool operator !=(Result<TValue, TProblem> left, Result<TValue, TProblem> right)
    {
        return !left.Equals(right);
    }

    /// <summary>Less than operator.</summary>
    public static bool operator <(Result<TValue, TProblem> left, Result<TValue, TProblem> right)
    {
        return left.CompareTo(right) < 0;
    }

    /// <summary>Less than or equal operator.</summary>
    public static bool operator <=(Result<TValue, TProblem> left, Result<TValue, TProblem> right)
    {
        return left.CompareTo(right) <= 0;
    }

    /// <summary>Greater than operator.</summary>
    public static bool operator >(Result<TValue, TProblem> left, Result<TValue, TProblem> right)
    {
        return left.CompareTo(right) > 0;
    }

    /// <summary>Greater than or equal operator.</summary>
    public static bool operator >=(Result<TValue, TProblem> left, Result<TValue, TProblem> right)
    {
        return left.CompareTo(right) >= 0;
    }
}
