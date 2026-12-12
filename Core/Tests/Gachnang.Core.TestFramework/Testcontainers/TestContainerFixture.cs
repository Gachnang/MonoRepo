using DotNet.Testcontainers.Containers;
using Xunit;

namespace Gachnang.Core.Testcontainers;

/// <summary>Base class that wraps any Testcontainers container with xUnit's IAsyncLifetime fixture lifecycle.</summary>
/// <typeparam name="T">The container type, constrained to IContainer from Testcontainers.</typeparam>
public abstract class TestContainerFixture<T> : IAsyncLifetime
    where T : IContainer
{
    /// <summary>Creates the fixture with a pre-configured container instance.</summary>
    /// <param name="container">The configured container to manage.</param>
    protected TestContainerFixture(T container)
    {
        Container = container;
    }

    /// <summary>The underlying container instance. Set by derived classes in their constructor.</summary>
    protected T Container { get; }

    // xUnit IAsyncLifetime interface implementations (no parameters allowed)
    async Task IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync(CancellationToken.None);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync(CancellationToken.None);
    }

    /// <summary>Starts the underlying container. Override for custom startup logic.</summary>
    public virtual Task StartAsync(CancellationToken ct = default)
    {
        return Container.StartAsync(ct);
    }

    /// <summary>Stops and disposes the underlying container. Override for custom teardown logic.</summary>
    public virtual Task StopAsync(CancellationToken ct = default)
    {
        return Container.StopAsync(ct);
    }

    /// <summary>Initializes the fixture by starting the container.</summary>
    protected virtual async Task InitializeAsync(CancellationToken ct = default)
    {
        await StartAsync(ct);
    }

    /// <summary>Disposes the fixture by stopping the container and disposing of it.</summary>
    protected virtual async Task DisposeAsync(CancellationToken ct = default)
    {
        await Container.StopAsync(ct);
        await Container.DisposeAsync();
    }
}
