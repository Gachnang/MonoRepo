using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;

namespace Gachnang.Core.Contexts;

internal sealed class DbContextMetadataAccessor
{
#pragma warning disable CS1574, CS1584, CS1581, CS1580 // XML comment has cref attribute 'DbContext.OnModelCreating(ModelBuilder)' that could not be resolved because its protected
    /// <summary>
    ///     The <see cref="DbContext.OnModelCreating(ModelBuilder)" /> only called once per <see cref="DbContext" /> type,
    ///     not per instance or service provider. That means we have to store the metadata also per <see cref="DbContext" />
    ///     type, regardless of instance or service provider, therefore we use old style Singleton-Pattern.
    /// </summary>
#pragma warning restore CS1574, CS1584, CS1581, CS1580
    public static readonly DbContextMetadataAccessor Instance = new();

    private readonly ConcurrentDictionary<Type, DbContextMetadata> _metadata = new();

    /// <summary>Retrieves metadata about the database context.</summary>
    /// <param name="dbContextType">Specifies the type of the database context for which metadata is being requested.</param>
    public IDbContextMetadata GetDbContextMetadata(Type dbContextType)
    {
        return _metadata.GetOrAdd(dbContextType, static _ => new());
    }
}
