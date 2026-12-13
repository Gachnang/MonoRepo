using System.Text.Json;
using Gachnang.Core.Api;
using Gachnang.Core.Extensions;
using Gachnang.Core.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Refit;

namespace Gachnang.Core;

/// <summary>Provides extension methods for <see cref="IServiceCollection" /> to register Gachnang.Core.ApiClient.</summary>
public static class ServiceRegistrationCoreApiClient
{
    /// <summary>Adds the Gachnang.Core.Common services to the specified <see cref="IServiceCollection" />.</summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <param name="apiAudience">The API audience to use for the client.</param>
    /// <returns>The same service collection so that multiple calls can be chained.</returns>
    public static IServiceCollection AddGachnangCoreApiClient(
        this IServiceCollection serviceCollection,
        ApiAudience apiAudience)
    {
        return serviceCollection
            // Requirements
            .AddGachnangCoreApplicationContract()
            // own
            .ConfigureJsonSerializerOptions(null, [new ResultJsonConverterFactory()])
            .AddSingleton(sp =>
            {
                JsonSerializerOptions json = sp.GetRequiredService<JsonSerializerOptions>();

                // Constructed before the ExceptionFactory closure so `settings` is definitely assigned at capture.
                RefitSettings settings = new()
                {
                    AllowUnmatchedRouteParameters = true,
                    HttpMessageHandlerFactory = () => new ApiAudienceHandler(apiAudience),
                    ContentSerializer = new SystemTextJsonContentSerializer(json),
                };

                // Success and JSON error bodies are deserialized into Result<TValue, TProblem> by the custom converter
                // (error bodies carry a JSON ProblemDetails via ToResult). Only non-JSON error bodies short-circuit to a
                // real ApiException: forcing deserialization there would throw a confusing JsonException,
                // e.g. "'S' is an invalid start" on a text/plain 500.
                settings.ExceptionFactory = async message =>
                {
                    if ((int)message.StatusCode < 400 || IsJsonContent(message.Content))
                    {
                        return null;
                    }

                    HttpRequestMessage request = message.RequestMessage ?? new HttpRequestMessage();
                    return await ApiException.Create(request, request.Method, message, settings);
                };

                return settings;
            });
    }

    /// <summary>Determines whether the response content is JSON, so it can be deserialized into a typed result.</summary>
    private static bool IsJsonContent(HttpContent? content)
    {
        if (content?.Headers.ContentType is not { } contentType)
        {
            return false;
        }

        string mediaType = contentType.MediaType ?? string.Empty;
        return mediaType.Contains("json", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Registers a Refit client for the given interface and fills the API audience route parameter.</summary>
    /// <typeparam name="TInterface">The Refit interface to register.</typeparam>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <param name="settingsFactory">A factory function to modify defined or create new Refit settings.</param>
    /// <returns>The <see cref="IHttpClientBuilder" /> to configure the HTTP client.</returns>
    public static IHttpClientBuilder AddGachnangCoreRefitClient<TInterface>(
        this IServiceCollection serviceCollection,
        Func<IServiceProvider, RefitSettings, RefitSettings>? settingsFactory = null)
        where TInterface : class
    {
        return serviceCollection.AddRefitGeneratedClient<TInterface>(sp =>
        {
            RefitSettings settings = sp.GetRequiredService<RefitSettings>();
            return settingsFactory != null ? settingsFactory(sp, settings) : settings;
        });
    }

    /// <summary>Registers a Refit client for the given interface and fills the API audience route parameter.</summary>
    /// <typeparam name="TInterface">The Refit interface to register.</typeparam>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <param name="baseAddress">The base address of the API.</param>
    /// <param name="settingsFactory">A factory function to modify defined or create new Refit settings.</param>
    /// <returns>The <see cref="IHttpClientBuilder" /> to configure the HTTP client.</returns>
    public static IHttpClientBuilder AddGachnangCoreRefitClient<TInterface>(
        this IServiceCollection serviceCollection,
        Uri baseAddress,
        Func<IServiceProvider, RefitSettings, RefitSettings>? settingsFactory = null)
        where TInterface : class
    {
        return serviceCollection
            .AddGachnangCoreRefitClient<TInterface>(settingsFactory)
            .ConfigureHttpClient(client =>
            {
                client.BaseAddress = baseAddress;
            });
    }
}
