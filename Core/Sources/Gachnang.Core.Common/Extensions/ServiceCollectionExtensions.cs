using System.Diagnostics.CodeAnalysis;
using Gachnang.Core.Context;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

// ReSharper disable UnusedMethodReturnValue.Global Reason: Core-Library Public API

namespace Gachnang.Core.Extensions;

/// <summary>Contains extension methods for <see cref="IServiceCollection" />.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Tries to get a service descriptor from the services.</summary>
    /// <typeparam name="TService">The type of the service.</typeparam>
    /// <param name="services">The services to get the service descriptor from.</param>
    /// <param name="serviceKey">The key of the service.</param>
    /// <param name="serviceDescriptor">The found service descriptor.</param>
    /// <returns><see langword="true" /> if the service descriptor was found, otherwise <see langword="false" />.</returns>
    public static bool TryGet<TService>(
        this IServiceCollection services,
        object? serviceKey,
        out ServiceDescriptor? serviceDescriptor)
        where TService : class
    {
        Type serviceType = typeof(TService);
        for (int i = services.Count - 1; i >= 0; i--)
        {
            if (services[i].ServiceType == serviceType && services[i].ServiceKey == serviceKey)
            {
                serviceDescriptor = services[i];
                return true;
            }
        }

        serviceDescriptor = null;
        return false;
    }

    /// <summary>Tries to get a service descriptor from the services.</summary>
    /// <typeparam name="TService">The type of the service.</typeparam>
    /// <param name="services">The services to get the service descriptor from.</param>
    /// <param name="serviceDescriptor">The found service descriptor.</param>
    /// <returns><see langword="true" /> if the service descriptor was found, otherwise <see langword="false" />.</returns>
    public static bool TryGet<TService>(
        this IServiceCollection services,
        [NotNullWhen(true)] out ServiceDescriptor? serviceDescriptor)
        where TService : class
    {
        Type serviceType = typeof(TService);
        for (int i = services.Count - 1; i >= 0; i--)
        {
            if (services[i].ServiceType == serviceType)
            {
                serviceDescriptor = services[i];
                return true;
            }
        }

        serviceDescriptor = null;
        return false;
    }

    /// <summary>Adds a <see cref="IContextSwitch{TSwitch}" /> to the services.</summary>
    /// <typeparam name="TSwitch">The type of the switch.</typeparam>
    /// <param name="services">The services to add the switch to.</param>
    /// <param name="initialState">Function to get the initial state of the switch.</param>
    /// <returns>A reference to this instance after the operation has completed.</returns>
    public static IServiceCollection AddContextSwitch<TSwitch>(
        this IServiceCollection services,
        Func<IServiceProvider, bool> initialState)
        where TSwitch : class
    {
        return services.AddSingleton<IContextSwitch<TSwitch>>(sp =>
            new ContextSwitch<TSwitch>(initialState.Invoke(sp)));
    }

    /// <summary>Adds a <see cref="IContextSwitch{TSwitch}" /> to the services.</summary>
    /// <typeparam name="TSwitch">The type of the switch.</typeparam>
    /// <param name="services">The services to add the switch to.</param>
    /// <param name="initialState">The initial state of the switch.</param>
    /// <returns>A reference to this instance after the operation has completed.</returns>
    public static IServiceCollection AddContextSwitch<TSwitch>(
        this IServiceCollection services,
        bool initialState = false)
        where TSwitch : class
    {
        return services.AddSingleton<IContextSwitch<TSwitch>, ContextSwitch<TSwitch>>(_ => new(initialState));
    }

    /// <summary>Adds a <see cref="IContextValue{TValue}" /> to the services.</summary>
    /// <typeparam name="TValue"></typeparam>
    /// <param name="services">The services to add the value to.</param>
    /// <param name="initialState">The initial state of the value.</param>
    /// <returns>A reference to this instance after the operation has completed.</returns>
    public static IServiceCollection AddContextValue<TValue>(
        this IServiceCollection services,
        TValue initialState = default!)
    {
        return services.AddSingleton<IContextValue<TValue>, ContextValue<TValue>>(_ => new(initialState));
    }

    /// <summary>Adds a <see cref="IContextValue{TValue}" /> to the services.</summary>
    /// <typeparam name="TValue"></typeparam>
    /// <param name="services">The services to add the value to.</param>
    /// <param name="initialState">Function to get the initial state of the value.</param>
    /// <returns>A reference to this instance after the operation has completed.</returns>
    public static IServiceCollection AddContextValue<TValue>(
        this IServiceCollection services,
        Func<IServiceProvider, TValue> initialState)
    {
        return services.AddSingleton<IContextValue<TValue>, ContextValue<TValue>>(sp => new(initialState.Invoke(sp)));
    }

    /// <summary>Adds a forward for a service to another services.
    ///     <para>Allows an implementation to have multiple interfaces without creating a new instance.</para>
    /// </summary>
    /// <typeparam name="TService">The service to forward from.</typeparam>
    /// <typeparam name="TServiceToForwardTo">The service to forward to.</typeparam>
    /// <param name="services">The services to add the forward to.</param>
    /// <returns>A reference to this instance after the operation has completed.</returns>
    public static IServiceCollection AddForward<TService, TServiceToForwardTo>(this IServiceCollection services)
        where TService : class
        where TServiceToForwardTo : TService
    {
        return services.AddTransient<TService>(sp => sp.GetRequiredService<TServiceToForwardTo>());
    }

    /// <summary>Adds a forward for a service to another services.
    ///     <para>Allows an implementation to have multiple interfaces without creating a new instance.</para>
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the service to.</param>
    /// <param name="serviceType">The type of the service to register.</param>
    /// <param name="implementationType">The implementation type of the service.</param>
    /// <returns>A reference to this instance after the operation has completed.</returns>
    public static IServiceCollection AddForward(
        this IServiceCollection services,
        Type serviceType,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type implementationType)
    {
        return services.AddTransient(serviceType, sp => sp.GetRequiredService(implementationType));
    }

    /// <summary>
    ///     Tries to get the <see cref="IConfiguration" /> from the services.
    ///     <para>
    ///         Only works if a singleton of <see cref="HostBuilderContext" /> or <see cref="IConfiguration" /> is registered
    ///         in the services.
    ///     </para>
    /// </summary>
    /// <param name="services">The services to get the <see cref="IConfiguration" /> from.</param>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when no configuration is found in the services. Register a
    ///     <see cref="HostBuilderContext" /> or <see cref="IConfiguration" /> in the services as singleton.
    /// </exception>
    public static IConfiguration GetConfiguration(this IServiceCollection services)
    {
        if (services.TryGet<HostBuilderContext>(out ServiceDescriptor? serviceDescriptor))
        {
            HostBuilderContext? hostBuilderContext = (serviceDescriptor.IsKeyedService
                ? serviceDescriptor.KeyedImplementationInstance
                : serviceDescriptor.ImplementationInstance) as HostBuilderContext;

            if (hostBuilderContext?.Configuration != null)
            {
                return hostBuilderContext.Configuration;
            }
        }

        if (services.TryGet<IConfiguration>(out serviceDescriptor) &&
            (serviceDescriptor.IsKeyedService
                ? serviceDescriptor.KeyedImplementationInstance
                : serviceDescriptor.ImplementationInstance) is IConfiguration config)
        {
            return config;
        }

        throw new InvalidOperationException("No configuration found in services.");
    }
}
