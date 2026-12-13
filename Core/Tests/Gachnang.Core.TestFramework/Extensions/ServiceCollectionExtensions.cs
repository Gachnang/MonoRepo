using Gachnang.Core.Logger;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// ReSharper disable UnusedMethodReturnValue.Global Reason: Core-Library

namespace Gachnang.Core.Extensions;

/// <summary>Extensions for <see cref="IServiceCollection" />.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Registers a fake logging service within the dependency injection container.</summary>
    /// <param name="services">The collection of services to which the fake logger will be added.</param>
    /// <param name="minLogLevel">Specifies the minimum log level for the logger to capture messages.</param>
    /// <param name="minLogLevelPerCategory">
    ///     Allows setting different minimum log levels for specific logging categories.
    ///     String must be equal as the full name of the type.
    /// </param>
    /// <param name="logToConsole">Specifies whether the logger should log to the console.</param>
    public static IServiceCollection AddFakeLogger(
        this IServiceCollection services,
        LogLevel minLogLevel = LogLevel.None,
        Dictionary<string, LogLevel>? minLogLevelPerCategory = null,
        bool logToConsole = true)
    {
        return services
            .AddSingleton<FakeLoggerFactory>(_ => new(minLogLevel, minLogLevelPerCategory, logToConsole))
            .AddForward<ILoggerFactory, FakeLoggerFactory>()
            .AddTransient(typeof(ILogger<>), typeof(FakeLogger<>));
    }
}
