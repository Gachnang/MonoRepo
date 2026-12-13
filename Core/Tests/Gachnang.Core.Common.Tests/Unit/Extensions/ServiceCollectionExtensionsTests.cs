using Gachnang.Core.Context;
using Gachnang.Core.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Core.Unit.Extensions;

#pragma warning disable CS1574 // XML comment has cref attribute that could not be resolved - The cref attribute is correct, but the referenced type is not in the same project.
/// <summary>Tests for <see cref="Persistence.Extensions.ServiceCollectionExtensions" />.</summary>
public class ServiceCollectionExtensionsTests
{
    /// <summary>Sets up the test scope.</summary>
    private static IServiceCollection GetTestScope()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(_ => TimeProvider.System);
        return services;
    }

    /// <summary>
    ///     Tests the
    ///     <see
    ///         cref="Persistence.Extensions.ServiceCollectionExtensions.TryGet{TService}(IServiceCollection, object?, out ServiceDescriptor?)" />
    ///     method. Ensures that it returns true when the service descriptor is found.
    /// </summary>
    [Fact(DisplayName = "TryGet_WithServiceKey_ShouldReturnTrue_WhenServiceDescriptorIsFound")]
    public void TryGet_WithServiceKey_ShouldReturnTrue_WhenServiceDescriptorIsFound()
    {
        // Arrange
        IServiceCollection services = GetTestScope();
        ServiceDescriptor descriptor = new(typeof(string), "test");
        services.Add(descriptor);

        // Act
        bool result = services.TryGet<string>(null, out ServiceDescriptor? serviceDescriptor);

        // Assert
        Assert.True(result);
        Assert.Equal(descriptor, serviceDescriptor);
    }

    /// <summary>
    ///     Tests the
    ///     <see
    ///         cref="Persistence.Extensions.ServiceCollectionExtensions.TryGet{TService}(IServiceCollection, out ServiceDescriptor?)" />
    ///     method. Ensures that it returns true when the service descriptor is found.
    /// </summary>
    [Fact(DisplayName = "TryGet_ShouldReturnTrue_WhenServiceDescriptorIsFound")]
    public void TryGet_ShouldReturnTrue_WhenServiceDescriptorIsFound()
    {
        // Arrange
        IServiceCollection services = GetTestScope();
        ServiceDescriptor descriptor = new(typeof(string), "test");
        services.Add(descriptor);

        // Act
        bool result = services.TryGet<string>(out ServiceDescriptor? serviceDescriptor);

        // Assert
        Assert.True(result);
        Assert.Equal(descriptor, serviceDescriptor);
    }

    /// <summary>
    ///     Tests the
    ///     <see
    ///         cref="Persistence.Extensions.ServiceCollectionExtensions.AddContextSwitch{TSwitch}(IServiceCollection, Func{IServiceProvider, bool})" />
    ///     method. Ensures that it adds a context switch to the services.
    /// </summary>
    [Fact(DisplayName = "AddContextSwitch_WithFunc_ShouldAddContextSwitch")]
    public void AddContextSwitch_WithFunc_ShouldAddContextSwitch()
    {
        // Arrange
        IServiceCollection services = GetTestScope();

        // Act
        services.AddContextSwitch<string>(_ => true);
        ServiceProvider serviceProvider = services.BuildServiceProvider();
        IContextSwitch<string> contextSwitch = serviceProvider.GetRequiredService<IContextSwitch<string>>();

        // Assert
        Assert.NotNull(contextSwitch);
        Assert.True(contextSwitch.IsEnabled);
    }

    /// <summary>
    ///     Tests the
    ///     <see cref="Persistence.Extensions.ServiceCollectionExtensions.AddContextSwitch{TSwitch}(IServiceCollection, bool)" />
    ///     method. Ensures that it adds a context switch to the services.
    /// </summary>
    [Fact(DisplayName = "AddContextSwitch_WithBool_ShouldAddContextSwitch")]
    public void AddContextSwitch_WithBool_ShouldAddContextSwitch()
    {
        // Arrange
        IServiceCollection services = GetTestScope();

        // Act
        services.AddContextSwitch<string>(true);
        ServiceProvider serviceProvider = services.BuildServiceProvider();
        IContextSwitch<string> contextSwitch = serviceProvider.GetRequiredService<IContextSwitch<string>>();

        // Assert
        Assert.NotNull(contextSwitch);
        Assert.True(contextSwitch.IsEnabled);
    }

    /// <summary>
    ///     Tests the
    ///     <see cref="Persistence.Extensions.ServiceCollectionExtensions.AddContextValue{TValue}(IServiceCollection, TValue)" />
    ///     method. Ensures that it adds a context value to the services.
    /// </summary>
    [Fact(DisplayName = "AddContextValue_WithValue_ShouldAddContextValue")]
    public void AddContextValue_WithValue_ShouldAddContextValue()
    {
        // Arrange
        IServiceCollection services = GetTestScope();

        // Act
        services.AddContextValue("initial");
        ServiceProvider serviceProvider = services.BuildServiceProvider();
        IContextValue<string> contextValue = serviceProvider.GetRequiredService<IContextValue<string>>();

        // Assert
        Assert.NotNull(contextValue);
        Assert.Equal("initial", contextValue.Current);
    }

    /// <summary>
    ///     Tests the
    ///     <see
    ///         cref="Persistence.Extensions.ServiceCollectionExtensions.AddContextValue{TValue}(IServiceCollection, Func{IServiceProvider, TValue})" />
    ///     method. Ensures that it adds a context value to the services.
    /// </summary>
    [Fact(DisplayName = "AddContextValue_WithFunc_ShouldAddContextValue")]
    public void AddContextValue_WithFunc_ShouldAddContextValue()
    {
        // Arrange
        IServiceCollection services = GetTestScope();

        // Act
        services.AddContextValue(_ => "initial");
        ServiceProvider serviceProvider = services.BuildServiceProvider();
        IContextValue<string> contextValue = serviceProvider.GetRequiredService<IContextValue<string>>();

        // Assert
        Assert.NotNull(contextValue);
        Assert.Equal("initial", contextValue.Current);
    }

    /// <summary>
    ///     Tests the
    ///     <see
    ///         cref="Persistence.Extensions.ServiceCollectionExtensions.AddForward{TService, TServiceToForwardTo}(IServiceCollection)" />
    ///     method. Ensures that it adds a forward for a service to another service.
    /// </summary>
    [Fact(DisplayName = "AddForward_ShouldAddForward")]
    public void AddForward_ShouldAddForward()
    {
        // Arrange
        IServiceCollection services = GetTestScope();
        services.AddTransient<TestService>();

        // Act
        services.AddForward<ITestService, TestService>();
        ServiceProvider serviceProvider = services.BuildServiceProvider();
        ITestService testService = serviceProvider.GetRequiredService<ITestService>();

        // Assert
        Assert.NotNull(testService);
        Assert.IsAssignableFrom<TestService>(testService);
    }

    /// <summary>
    ///     Tests the
    ///     <see
    ///         cref="Persistence.Extensions.ServiceCollectionExtensions.TryGet{TService}(IServiceCollection, object?, out ServiceDescriptor?)" />
    ///     method. Ensures that it returns false when the service descriptor is not found.
    /// </summary>
    [Fact(DisplayName = "TryGet_WithServiceKey_ShouldReturnFalse_WhenServiceDescriptorIsNotFound")]
    public void TryGet_WithServiceKey_ShouldReturnFalse_WhenServiceDescriptorIsNotFound()
    {
        // Arrange
        IServiceCollection services = GetTestScope();

        // Act
        bool result = services.TryGet<string>(null, out ServiceDescriptor? serviceDescriptor);

        // Assert
        Assert.False(result);
        Assert.Null(serviceDescriptor);
    }

    /// <summary>
    ///     Tests the
    ///     <see
    ///         cref="Persistence.Extensions.ServiceCollectionExtensions.TryGet{TService}(IServiceCollection, out ServiceDescriptor?)" />
    ///     method. Ensures that it returns false when the service descriptor is not found.
    /// </summary>
    [Fact(DisplayName = "TryGet_ShouldReturnFalse_WhenServiceDescriptorIsNotFound")]
    public void TryGet_ShouldReturnFalse_WhenServiceDescriptorIsNotFound()
    {
        // Arrange
        IServiceCollection services = GetTestScope();

        // Act
        bool result = services.TryGet<string>(out ServiceDescriptor? serviceDescriptor);

        // Assert
        Assert.False(result);
        Assert.Null(serviceDescriptor);
    }

    private interface ITestService;

    private sealed class TestService : ITestService;
}
#pragma warning restore CS1574
