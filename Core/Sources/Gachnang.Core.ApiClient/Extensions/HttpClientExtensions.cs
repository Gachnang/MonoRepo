using System.Net.Http.Json;
using System.Text.Json;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;

// ReSharper disable UnusedMember.Global Reason: Core-Library Public API

namespace Gachnang.Core.Extensions;

/// <summary>Extensions for <see cref="HttpClient" />.</summary>
public static class HttpClientExtensions
{
    /// <summary>Converts a <see cref="HttpResponseMessage" /> to a <see cref="Result{TValue, TProblem}" />.</summary>
    /// <typeparam name="TValue">The type of the value when the result is successful.</typeparam>
    /// <typeparam name="TProblem">The type of the problem when the result is faulted.</typeparam>
    /// <param name="httpResponseMessage">The <see cref="HttpResponseMessage" /> to convert.</param>
    /// <param name="jsonSerializerOptions">JsonSerializerOptions to control the behavior during deserialization.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken" /> to cancel the operation.</param>
    public static async Task<Result<TValue, TProblem>> ToResultAsync<TValue, TProblem>(
        this HttpResponseMessage httpResponseMessage,
        JsonSerializerOptions? jsonSerializerOptions = null,
        CancellationToken cancellationToken = default)
        where TProblem : Problem
    {
        // the returned value could be null or default(TValue), but because of generics, we cannot react on it
        if (httpResponseMessage.IsSuccessStatusCode)
        {
            return (await httpResponseMessage.Content.ReadFromJsonAsync<TValue>(
                jsonSerializerOptions,
                cancellationToken))!;
        }

        return (await httpResponseMessage.Content.ReadFromJsonAsync<TProblem>(jsonSerializerOptions, cancellationToken))
            !;
    }
}
