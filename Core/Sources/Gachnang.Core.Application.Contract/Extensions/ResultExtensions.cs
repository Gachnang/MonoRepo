using System.Runtime.CompilerServices;
using Gachnang.Core.Types;

// ReSharper disable UnusedMember.Global Reason: Core-Library Public API

namespace Gachnang.Core.Extensions;

/// <summary>Extensions for <see cref="Result{TValue,TProblem}" />.</summary>
public static class ResultExtensions
{
    /// <summary>If the result is successful, return the value, otherwise return the default value.</summary>
    /// <param name="result">
    ///     The result to get its <see cref="Result{TValue, TProblem}.Value" /> or
    ///     <paramref name="defaultValue" />.
    /// </param>
    /// <param name="defaultValue">The default value to return if the result is faulted.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TValue IfFaulted<TValue, TProblem>(this in Result<TValue, TProblem> result, TValue defaultValue)
    {
        return result.IsSuccess ? result.Value : defaultValue;
    }

    /// <summary>If the result is successful, return the value, otherwise return the result of the function.</summary>
    /// <param name="result">
    ///     The result to get its <see cref="Result{TValue, TProblem}.Value" /> or result of
    ///     <paramref name="defaultFunc" />.
    /// </param>
    /// <param name="defaultFunc">The function to return the default value.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TValue IfFaulted<TValue, TProblem>(
        this in Result<TValue, TProblem> result,
        Func<TProblem, TValue> defaultFunc)
    {
        return result.IsSuccess ? result.Value : defaultFunc(result.Problem);
    }

    /// <summary>If the result is successful, return the value, otherwise return the result of the function.</summary>
    /// <typeparam name="TValue">The type of the value when the <paramref name="result" /> is successful.</typeparam>
    /// <typeparam name="TProblem">The type of the error when the <paramref name="result" /> is faulted.</typeparam>
    /// <typeparam name="TArg">The type of the argument to pass into the functions.</typeparam>
    /// <param name="result">
    ///     The result to get its <see cref="Result{TValue, TProblem}.Value" /> or result of
    ///     <paramref name="defaultFunc" />.
    /// </param>
    /// <param name="defaultFunc">The function to return the default value.</param>
    /// <param name="funcArgument">An argument value to pass into the function <paramref name="defaultFunc" />.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TValue IfFaulted<TValue, TProblem, TArg>(
        this in Result<TValue, TProblem> result,
        Func<TProblem, TArg, TValue> defaultFunc,
        TArg funcArgument)
    {
        return result.IsSuccess ? result.Value : defaultFunc(result.Problem, funcArgument);
    }

    /// <summary>Match the result with two functions.</summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <typeparam name="TValue">The type of the value when the <paramref name="result" /> is successful.</typeparam>
    /// <typeparam name="TProblem">The type of the error when the <paramref name="result" /> is faulted.</typeparam>
    /// <param name="result">The result to get its matched values.</param>
    /// <param name="successfulFunc">The function to call if the result is successful.</param>
    /// <param name="faultedFunc">The function to call if the result is faulted.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TResult Match<TResult, TValue, TProblem>(
        this in Result<TValue, TProblem> result,
        Func<TValue, TResult> successfulFunc,
        Func<TProblem, TResult> faultedFunc)
    {
        return result.IsSuccess ? successfulFunc(result.Value) : faultedFunc(result.Problem);
    }

    /// <summary>Match the result with two functions.</summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <typeparam name="TValue">The type of the value when the <paramref name="result" /> is successful.</typeparam>
    /// <typeparam name="TProblem">The type of the error when the <paramref name="result" /> is faulted.</typeparam>
    /// <typeparam name="TArg">The type of the argument to pass into the functions.</typeparam>
    /// <param name="result">The result to get its matched values.</param>
    /// <param name="successfulFunc">The function to call if the result is successful.</param>
    /// <param name="faultedFunc">The function to call if the result is faulted.</param>
    /// <param name="funcArgument">
    ///     An argument value to pass into the function <paramref name="successfulFunc" /> or
    ///     <paramref name="faultedFunc" />.
    /// </param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TResult Match<TResult, TValue, TProblem, TArg>(
        this in Result<TValue, TProblem> result,
        Func<TValue, TArg, TResult> successfulFunc,
        Func<TProblem, TArg, TResult> faultedFunc,
        TArg funcArgument)
    {
        return result.IsSuccess
            ? successfulFunc(result.Value, funcArgument)
            : faultedFunc(result.Problem, funcArgument);
    }

    /// <summary>Match the result with two functions.</summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <typeparam name="TValue">The type of the value when the <paramref name="result" /> is successful.</typeparam>
    /// <typeparam name="TProblem">The type of the error when the <paramref name="result" /> is faulted.</typeparam>
    /// <typeparam name="TArgOne">The type of the first argument to pass into the functions.</typeparam>
    /// <typeparam name="TArgTwo">The type of the second argument to pass into the functions.</typeparam>
    /// <param name="result">The result to get its matched values.</param>
    /// <param name="successfulFunc">The function to call if the result is successful.</param>
    /// <param name="faultedFunc">The function to call if the result is faulted.</param>
    /// <param name="funcArgumentOne">
    ///     The first argument value to pass into the function <paramref name="successfulFunc" /> or
    ///     <paramref name="faultedFunc" />.
    /// </param>
    /// <param name="funcArgumentTwo">
    ///     The second argument value to pass into the function <paramref name="successfulFunc" /> or
    ///     <paramref name="faultedFunc" />.
    /// </param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TResult Match<TResult, TValue, TProblem, TArgOne, TArgTwo>(
        this in Result<TValue, TProblem> result,
        Func<TValue, TArgOne, TArgTwo, TResult> successfulFunc,
        Func<TProblem, TArgOne, TArgTwo, TResult> faultedFunc,
        TArgOne funcArgumentOne,
        TArgTwo funcArgumentTwo)
    {
        return result.IsSuccess
            ? successfulFunc(result.Value, funcArgumentOne, funcArgumentTwo)
            : faultedFunc(result.Problem, funcArgumentOne, funcArgumentTwo);
    }
}
