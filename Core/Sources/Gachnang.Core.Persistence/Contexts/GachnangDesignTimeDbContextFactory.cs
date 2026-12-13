using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;

// ReSharper disable VirtualMemberNeverOverridden.Global Reason: Core-Library Public API

namespace Gachnang.Core.Contexts;

/// <summary>A factory for creating instances of <typeparamref name="TDbContext" />.</summary>
[ExcludeFromCodeCoverage(Justification = "Design-Time-DbContextFactory")]
public abstract class GachnangDesignTimeDbContextFactory<TDbContext> : IDesignTimeDbContextFactory<TDbContext>
    where TDbContext : DbContext
{
    /// <inheritdoc />
    public TDbContext CreateDbContext(string[] args)
    {
        ServiceCollection serviceCollection = new();
        ConfigureServiceCollection(serviceCollection);

        DbContextOptionsBuilder<TDbContext> optionsBuilder = new();
        optionsBuilder.UseApplicationServiceProvider(serviceCollection.BuildServiceProvider());
        ConfigureOptionsBuilder(optionsBuilder);

        return CreateDbContext(optionsBuilder.Options);
    }

    /// <summary>Configures the service collection for dependency injection.</summary>
    /// <param name="serviceCollection">Used to register services for dependency injection in the application.</param>
    protected virtual void ConfigureServiceCollection(IServiceCollection serviceCollection)
    {
        serviceCollection.AddGachnangCoreDomain();
    }

    /// <summary>Configures the options for a DbContext instance.</summary>
    /// <param name="optionsBuilder">Used to set up the options for the database context.</param>
    protected abstract void ConfigureOptionsBuilder(DbContextOptionsBuilder optionsBuilder);

    /// <summary>Creates a new instance of the database context using the specified options.</summary>
    /// <param name="options">Specifies the configuration settings for the database context.</param>
    /// <returns>Returns a new instance of the database context.</returns>
    protected abstract TDbContext CreateDbContext(DbContextOptions<TDbContext> options);
}
