using System.Runtime.CompilerServices;
using System.Text.Json;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using StatusCodes = Gachnang.Core.Api.StatusCodes;

// ReSharper disable MemberCanBePrivate.Global Reason: Core-Library

namespace Gachnang.Core.Extensions;

/// <summary>Extensions for <see cref="Result{TValue,TProblem}" />.</summary>
public static class ResultExtensions
{
    /// <summary>
    ///     If the result is successful, return the value as OK 200, otherwise return the problem as
    ///     <see cref="IResult" />.
    /// </summary>
    /// <param name="result">The result to get as <see cref="IResult" />.</param>
    /// <param name="options">The JSON serializer options to use.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IResult ToOkResult<TValue, TProblem>(
        this in Result<TValue, TProblem> result,
        JsonSerializerOptions options)
        where TProblem : Problem
    {
        return result.ToResult(options, StatusCodes.Status200OK);
    }

    /// <summary>
    ///     If the result is successful, return the value as OK 200, otherwise return the problem as
    ///     <see cref="IResult" />.
    /// </summary>
    /// <param name="result">The result to get as <see cref="IResult" />.</param>
    /// <param name="options">The JSON serializer options to use.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IResult ToCreatedResult<TValue, TProblem>(
        this in Result<TValue, TProblem> result,
        JsonSerializerOptions options)
        where TProblem : Problem
    {
        return result.ToResult(options, StatusCodes.Status201Created);
    }

    /// <summary>If the result is successful, return the value, otherwise return the problem as <see cref="IResult" />.</summary>
    /// <param name="result">The result to get as <see cref="IResult" />.</param>
    /// <param name="options">The JSON serializer options to use.</param>
    /// <param name="statusCode">The status code to use when result is successful.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IResult ToResult<TValue, TProblem>(
        this in Result<TValue, TProblem> result,
        JsonSerializerOptions options,
        int statusCode)
        where TProblem : Problem
    {
        return result.Match(
            static (v, o, s) => TypedResults.Json(v, o, statusCode: s),
            static (p, _, _) => p.ToResultProblem(),
            options,
            statusCode);
    }

    /// <summary>Converts a <see cref="Problem" /> into a <see cref="ProblemDetails" />.</summary>
    /// <typeparam name="TProblem">Represents the specific problem type.</typeparam>
    /// <param name="problem">The problem to get as <see cref="IResult" />.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IResult ToResultProblem<TProblem>(this TProblem problem)
        where TProblem : Problem
    {
        return TypedResults.Problem(problem.ToProblemDetails());
    }
}
