using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using Gachnang.Core.Api;
using Gachnang.Core.Api.Extensions;
using Gachnang.Core.Common;
using Gachnang.Core.Extensions;
using Gachnang.Core.Identity;
using Gachnang.Core.Localization;
using Gachnang.Core.Middlewares;
using Gachnang.Core.OpenApiTransformers;
using Gachnang.Core.Problems;
using Gachnang.Core.XmlComments;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSwag.AspNetCore;
using IPNetwork = System.Net.IPNetwork;

namespace Gachnang.Core;

/// <summary>Provides extension methods for <see cref="IServiceCollection" /> to register Gachnang.Core.Api.</summary>
public static class ServiceRegistrationCoreApi
{
    private const string CorsPolicyName = "default";

    /// <summary>Adds the Gachnang.Core.Api services to the specified <see cref="IServiceCollection" />.</summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <param name="apiAudiences">The current ApiAudience registered in the endpoints.</param>
    /// <param name="apiVersions">The current ApiVersion registered in the endpoints.</param>
    /// <param name="applicationParts">
    ///     List off <see cref="Assembly" />s to add as <see cref="ApplicationPart" />s to the list
    ///     of <see cref="ApplicationPartManager.ApplicationParts" /> on the <see cref="IMvcBuilder.PartManager" />.
    /// </param>
    /// <param name="openApiConfiguration">
    ///     An <see cref="Action{T}" /> to configure the
    ///     <see cref="Microsoft.AspNetCore.OpenApi.OpenApiOptions" />.
    /// </param>
    /// <returns>The same service collection so that multiple calls can be chained.</returns>
#pragma warning disable MA0051 // Method is too long, but acceptable for this kind of method
    public static IServiceCollection AddGachnangCoreApi(
#pragma warning restore MA0051
        this IServiceCollection serviceCollection,
        ApiAudience[]? apiAudiences = null,
        string[]? apiVersions = null,
        IEnumerable<Assembly>? applicationParts = null,
        Action<OpenApiOptions>? openApiConfiguration = null)
    {
        // Configuration
        IConfiguration configuration = serviceCollection.GetConfiguration();

        // application parts
        if (applicationParts != null)
        {
            IMvcBuilder mvcBuilder = serviceCollection.AddControllers().AddControllersAsServices();
            foreach (Assembly applicationPart in applicationParts)
            {
                mvcBuilder.AddApplicationPart(applicationPart);
            }
        }

        // OpenApi 
        serviceCollection.AddOpenApi(apiAudiences, apiVersions, openApiConfiguration);

        // Prevent duplicate registration of following services
        if (serviceCollection.TryGetWeakReferenceValue(nameof(AddGachnangCoreApi), out bool alreadyRegistered) &&
            alreadyRegistered)
        {
            return serviceCollection;
        }

        serviceCollection.SetWeakReferenceValue(nameof(AddGachnangCoreApi), true);

        // OpenApi and API versioning
        serviceCollection.AddEndpointsApiExplorer();

        // ApiAudience
        serviceCollection.Configure<RouteOptions>(options =>
            options.ConstraintMap.Add(ApiConsts.ApiAudienceConstraint, typeof(ApiAudienceConstraint)));
        serviceCollection.TryAddEnumerable(
            new[]
            {
                ServiceDescriptor.Transient<IApiDescriptionProvider, ApiVersionDescriptionProvider>(),
                ServiceDescriptor.Transient<IApiDescriptionProvider, ApiAudienceDescriptionProvider>(),
            });

        // CORS - blank entries are dropped; the rest must be canonical origins or the explicit '*' wildcard, so a
        // blank value cannot silently produce a policy that matches no browser and blocks every cross-origin call.
        string[] corsOrigins = (configuration.GetSection(nameof(CorsOption)).Get<CorsOption>()?.Origins ?? [])
            .Where(static origin => !string.IsNullOrWhiteSpace(origin))
            .Select(static origin => origin.Trim())
            .ToArray();
        foreach (string corsOrigin in corsOrigins)
        {
            if (!corsOrigin.Equals("*", StringComparison.OrdinalIgnoreCase) && !IsCanonicalOrigin(corsOrigin))
            {
                throw new InvalidOperationException(
                    $"{nameof(CorsOption)}:{nameof(CorsOption.Origins)} entry '{corsOrigin}' is not a canonical origin like 'https://host:port' (no trailing slash, explicit default port, credentials or fragment) and is not the '*' wildcard.");
            }
        }

        // The unset wildcard is decided against IHostEnvironment, not the 'environment' configuration key, so a stray
        // config value cannot spoof Development and open the policy on a host that is really Production.
        serviceCollection.AddCors();
        serviceCollection
            .AddOptions<CorsOptions>()
            .Configure<IHostEnvironment>((options, hostEnvironment) => options.AddPolicy(
                CorsPolicyName,
                policy =>
                {
                    if (corsOrigins.Length == 0 && !hostEnvironment.IsDevelopment())
                    {
                        throw new InvalidOperationException(
                            $"{nameof(CorsOption)}:{nameof(CorsOption.Origins)} is not configured. Set the allowed origins, or a '*' entry for the wildcard policy explicitly; outside Development the wildcard is never the implicit default.");
                    }

                    policy.AllowAnyHeader().AllowAnyMethod();
                    if (corsOrigins.Length == 0 || corsOrigins.Contains("*", StringComparer.OrdinalIgnoreCase))
                    {
#pragma warning disable S5122 // Restrict this CORS policy to trusted origins - wildcard only in Development or behind an explicit '*' entry
                        policy.AllowAnyOrigin();
#pragma warning restore S5122
                    }
                    else
                    {
                        policy.WithOrigins(corsOrigins);
                    }
                }));

        serviceCollection.Configure<ProxyOption>(configuration.GetSection(nameof(ProxyOption)));
        serviceCollection
            .AddOptions<ForwardedHeadersOptions>()
            .Configure<IOptions<ProxyOption>, IHostEnvironment>((options, proxyOptions, hostEnvironment) =>
            {
                // every caller trusted as a proxy may forge the client address and the protocol, so outside
                // Development the proxies have to be declared and only loopback stays trusted implicitly -
                // the host environment decides, never the 'environment' configuration key
                if (proxyOptions.Value.KnownProxies.Length == 0 && !hostEnvironment.IsDevelopment())
                {
                    throw new InvalidOperationException(
                        $"{nameof(ProxyOption)}:{nameof(ProxyOption.KnownProxies)} is not configured. Outside Development every proxy in front of the api - the gateway, a TLS terminator - must be declared by address or CIDR network.");
                }

                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor |
                    ForwardedHeaders.XForwardedProto |
                    ForwardedHeaders.XForwardedHost;
                options.KnownIPNetworks.Clear();
                options.KnownProxies.Clear();

                // the development gateway reaches the api over loopback, and loopback is the only implicit trust
                options.KnownProxies.Add(IPAddress.Loopback);
                options.KnownProxies.Add(IPAddress.IPv6Loopback);
                foreach (string proxy in proxyOptions.Value.KnownProxies)
                {
                    if (!IPNetwork.TryParse(proxy, out IPNetwork network))
                    {
                        // only the canonical written form is accepted: shorthands parse to unexpected addresses
                        // ('172.16' becomes 172.0.0.16, '010.1.1.1' is octal and becomes 8.1.1.1)
                        if (!IPAddress.TryParse(proxy, out IPAddress? address) ||
                            !address.ToString().Equals(proxy, StringComparison.OrdinalIgnoreCase))
                        {
                            throw new InvalidOperationException(
                                $"{nameof(ProxyOption)}:{nameof(ProxyOption.KnownProxies)} entry '{proxy}' is neither an address nor a CIDR network.");
                        }

                        network = new(address, address.AddressFamily == AddressFamily.InterNetwork ? 32 : 128);
                    }

                    options.KnownIPNetworks.Add(network);
                }
            });

        // authorization
        serviceCollection.AddAuthentication();
        serviceCollection.AddAuthorization();

        // problem details
        serviceCollection.AddProblemDetails(problemDetailsOptions =>
            problemDetailsOptions.CustomizeProblemDetails = CustomizeProblemDetails);

        return serviceCollection
            // dependencies
            .AddGachnangCoreCommon()
            .AddGachnangCoreApplicationContract()
            // middleware
            .AddHttpLogging(logging =>
            {
                logging.LoggingFields = HttpLoggingFields.RequestProperties |
                    HttpLoggingFields.RequestQuery |
                    HttpLoggingFields.ResponsePropertiesAndHeaders;
                logging.CombineLogs = false;
            })
            .AddSingleton<AuthenticationStateMiddleware>()
            .AddSingleton<ApiAudienceMiddleware>()
            // swagger
            .Configure<OpenApiOption>(configuration.GetSection(nameof(OpenApiOption)))
            // language
            .AddLocalization()
            .AddRequestLocalization(options =>
            {
                options
                    .SetDefaultCulture(LocalizationConsts.DefaultCultureCode)
                    .AddSupportedCultures(LocalizationConsts.AvailableLanguages)
                    .AddSupportedUICultures(LocalizationConsts.AvailableLanguages);
            });
    }

    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification
            = "Single responsibility (configure OpenAPI); each section is a distinct configuration phase necessary for the operation.")]
    private static IServiceCollection AddOpenApi(
        this IServiceCollection serviceCollection,
        ApiAudience[]? apiAudiences = null,
        string[]? apiVersions = null,
        Action<OpenApiOptions>? openApiConfiguration = null)
    {
        // schema documentation of the objects the endpoints request and return
        serviceCollection.TryAddSingleton<XmlCommentSchemaRegistry>();

        OpenApiDocumentNameProvider documentNameProvider;
        if (serviceCollection.TryGet<OpenApiDocumentNameProvider>(out ServiceDescriptor? serviceDescriptor))
        {
            documentNameProvider = (OpenApiDocumentNameProvider)serviceDescriptor.ImplementationInstance!;

            // append missing audience and version
            if (apiVersions != null)
            {
                foreach (string apiVersion in apiVersions)
                {
                    if (!documentNameProvider.ApiVersions.Contains(apiVersion))
                    {
                        documentNameProvider.ApiVersions = documentNameProvider
                            .ApiVersions.Concat(
                                new[]
                                {
                                    apiVersion,
                                })
                            .ToArray();
                    }
                }
            }

            if (apiAudiences != null)
            {
                foreach (ApiAudience apiAudience in apiAudiences)
                {
                    if (!documentNameProvider.ApiAudiences.Contains(apiAudience))
                    {
                        documentNameProvider.ApiAudiences = documentNameProvider
                            .ApiAudiences.Concat(
                                new[]
                                {
                                    apiAudience,
                                })
                            .ToArray();
                    }
                }
            }
        }
        else
        {
            documentNameProvider = new(apiAudiences, apiVersions);
            serviceCollection.AddSingleton(documentNameProvider);
        }

        foreach ((ApiAudience apiAudience, string apiVersion, string documentName) in documentNameProvider
                     .GetDocumentNames())
        {
            if (serviceCollection.TryGet<IConfigureOptions<OpenApiOptions>>(documentName, out _))
            {
                // the version is already registered
                if (openApiConfiguration != null)
                {
                    // Add configuration from caller
                    serviceCollection.Configure<OpenApiOptions>(documentName, openApiConfiguration.Invoke);
                }

                continue;
            }

            // https://learn.microsoft.com/en-gb/aspnet/core/fundamentals/openapi/openapi-comments
            // The source generator doesn't handle overloads where the documentName parameter isn't a literal string expression.
            serviceCollection.TryAddSingleton<RequestLocalizationTransformer>();
            serviceCollection.AddOpenApi(
                $"{documentName}",
                options =>
                {
                    options
                        .ApplySecurityScheme()
                        .ApplyStronglyTypedIds()
                        .ApplyXmlComments()
                        .ApplyRequestLocalization()
                        .ApplyDocumentInfo()
                        .ApplyApiAudience(apiAudience)
                        .ApplyApiVersion(apiVersion);

                    // Clear out the default servers so we can fallback to
                    // whatever ports have been allocated for the service by Aspire / current environment
                    options.AddDocumentTransformer((document, _, _) =>
                    {
                        document.Servers = [];
                        return Task.CompletedTask;
                    });

                    // Add configuration from caller
                    openApiConfiguration?.Invoke(options);
                });
        }

        return serviceCollection;
    }

    private static IApplicationBuilder UseOpenApi(this IApplicationBuilder app)
    {
        app.UseEndpoints(endpoints => endpoints.MapOpenApi().CacheOutput());

        return app;
    }

    /// <summary>Configures the application to use Gachnang.Core.Api.</summary>
    /// <param name="app">
    ///     The application builder is used to configure middleware components in the request processing
    ///     pipeline.
    /// </param>
    /// <param name="swaggerUiConfiguration">
    ///     An <see cref="Action{T}" /> to configure the <see cref="SwaggerUiSettings" /> for
    ///     the Swagger UI.
    /// </param>
#pragma warning disable MA0051 // Method is too long, but acceptable for this kind of method
    public static IApplicationBuilder UseGachnangCoreApi(
#pragma warning restore MA0051
        this IApplicationBuilder app,
        Action<SwaggerUiSettings>? swaggerUiConfiguration = null)
    {
        IOptions<OpenApiOption> openApiOptions = app.ApplicationServices.GetRequiredService<IOptions<OpenApiOption>>();
        app
            // middleware / pipeline
            .UseForwardedHeaders()
            .UseHttpLogging()
            .UseHttpsRedirection()
            .UseCors(CorsPolicyName)
            .UseRouting()
            .UseMiddleware<ApiAudienceMiddleware>()
            // authorization
            .UseAuthentication()
            .UseAuthorization()
            .UseMiddleware<AuthenticationStateMiddleware>()
            // localization
            .UseRequestLocalization()
            // openApi
            .UseOpenApi()
            .UseEndpoints(endpoints => endpoints
                .MapGet(
                    OpenApiDto.Route,
                    ([FromServices] OpenApiDocumentNameProvider documentNameProvider) =>
                    {
                        // this endpoint is used by the gateway to retrieve infos about documents
                        return Task.FromResult(
                            Results.Ok(
                                documentNameProvider
                                    .GetDocumentNames()
                                    .Select(dn => new OpenApiDto
                                    {
                                        ApiAudience = dn.ApiAudience.ToStringFast(),
                                        ApiVersion = dn.ApiVersion,
                                        DocumentName = dn.DocumentName,
                                        Url = $"/openapi/{dn.DocumentName}.json",
                                    })
                                    .ToList()));
                    })
                .ExcludeFromDescription())
            // swagger
            .UseSwaggerUi(options =>
            {
                options.DocumentPath = "/openapi/{documentName}.json";
                options.Path = "/swagger";

                options.EnableTryItOut = true;
                options.WithCredentials = true;

                if (string.IsNullOrEmpty(openApiOptions.Value.OAuth.ClientId) ||
                    string.IsNullOrEmpty(openApiOptions.Value.OAuth.ClientSecret))
                {
                    if (!app.ApplicationServices.GetRequiredService<IHostEnvironment>().IsDevelopment())
                    {
                        throw new InvalidOperationException(
                            $"{nameof(OpenApiOption)}:{nameof(OpenApiOption.OAuth)}:{nameof(OpenApiOption.OpenApiOAuthOptions.ClientId)} and :{nameof(OpenApiOption.OpenApiOAuthOptions.ClientSecret)} must be configured outside Development; the Swagger UI cannot log in without its OAuth client.");
                    }

                    // the Development fallback client the auth server seeds for the Swagger UIs
                    openApiOptions.Value.OAuth.ClientId = "swagger-ui";
                    openApiOptions.Value.OAuth.ClientSecret = "swagger-ui";
                }

                options.OAuth2Client = new()
                {
                    ClientId = openApiOptions.Value.OAuth.ClientId,
                    ClientSecret = openApiOptions.Value.OAuth.ClientSecret,
                    AppName = openApiOptions.Value.OAuth.AppName,
                    UsePkceWithAuthorizationCodeGrant
                        = openApiOptions.Value.OAuth.UsePkceWithAuthorizationCodeGrant,
                };
                options.OAuth2Client.Scopes!.Add(GachnangScopes.OpenId);
                options.OAuth2Client.Scopes!.Add(GachnangScopes.Profile);
                options.OAuth2Client.Scopes!.Add(GachnangScopes.Roles);

                options.SwaggerRoutesFactory = (request, _) =>
                {
                    OpenApiDocumentNameProvider openApiService = request.HttpContext.RequestServices
                        .GetRequiredService<OpenApiDocumentNameProvider>();

                    return Task.FromResult(
                        openApiService
                            .GetDocumentNames()
                            .Select(dn => new SwaggerUiRoute(
                                dn.DocumentName.ToUpperInvariant(),
                                $"/openapi/{dn.DocumentName}.json")));
                };

                swaggerUiConfiguration?.Invoke(options);
            });

        return app;
    }

    /// <summary>
    ///     Tells whether <paramref name="origin" /> is the canonical <c>scheme://host[:port]</c> serialization a browser
    ///     sends in its Origin header.
    /// </summary>
    private static bool IsCanonicalOrigin(string origin)
    {
        return Uri.TryCreate(origin, UriKind.Absolute, out Uri? uri) &&
            (uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
                uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)) &&
            // a trailing slash, an explicit default port, userinfo or a fragment all drop out of the canonical
            // serialization, so such an entry can never equal the Origin a browser sends and is rejected here
            uri
                .GetComponents(UriComponents.SchemeAndServer, UriFormat.Unescaped)
                .Equals(origin, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Customizes problem details by adding trace and authentication information to the problem details extensions.</summary>
    /// <param name="problemDetailsContext">
    ///     Provides context for the problem details, including HTTP context and extensions to
    ///     be modified.
    /// </param>
    private static void CustomizeProblemDetails(ProblemDetailsContext problemDetailsContext)
    {
        // handle ProblemException
        if (problemDetailsContext.Exception is ProblemException problemException)
        {
            // A ProblemException should never be thrown, so the result-pattern is not used right
            // except for <see cref="ConcurrencyProblem" /> which could be the real error from the data layer.
            if (problemException.Problem is not ConcurrencyProblem)
            {
                ILogger<ProblemDetailsContext>? logger = problemDetailsContext.HttpContext.RequestServices
                    .GetService<ILogger<ProblemDetailsContext>>();

                logger?.LogWarning(
                    problemDetailsContext.Exception,
                    "A ProblemException was thrown which indicates a wrongfully used result-pattern");
            }

            // we overwrite the ProblemDetails created by the ProblemDetails middleware,
            // at least take the additional properties from the ProblemDetails created by the middleware, if any
            IDictionary<string, object?> extensions = problemDetailsContext.ProblemDetails.Extensions;

            problemDetailsContext.ProblemDetails = problemException.Problem.ToProblemDetails();

            foreach (KeyValuePair<string, object?> extension in extensions)
            {
                problemException.Problem.Extensions[extension.Key] = extension.Value;
            }

            // ensure the status code is set correctly
            problemDetailsContext.HttpContext.Response.StatusCode = problemDetailsContext.ProblemDetails.Status ?? 500;
        }

        // add trace information
        IActivityState? activityState = problemDetailsContext.HttpContext.RequestServices.GetService<IActivityState>();
        if (activityState != null)
        {
            problemDetailsContext.ProblemDetails.Extensions["traceId"] = activityState.TraceId;
            problemDetailsContext.ProblemDetails.Extensions["spanId"] = activityState.SpanId;
            problemDetailsContext.ProblemDetails.Extensions["parentId"] = activityState.ParentId;
        }

        // add authentication information
        IAuthenticationState? authenticationState
            = problemDetailsContext.HttpContext.RequestServices.GetService<IAuthenticationState>();
        if (authenticationState != null)
        {
            problemDetailsContext.ProblemDetails.Extensions["isAuthenticated"] = authenticationState.IsAuthenticated;
            if (authenticationState.IsAuthenticated)
            {
                problemDetailsContext.ProblemDetails.Extensions["userId"] = authenticationState.UserId;
                problemDetailsContext.ProblemDetails.Extensions["userName"] = authenticationState.UserName;
                problemDetailsContext.ProblemDetails.Extensions["tenantId"] = authenticationState.TenantId;
                problemDetailsContext.ProblemDetails.Extensions["tenantName"] = authenticationState.TenantName;
            }
        }
    }
}
