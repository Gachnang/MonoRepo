using System.Diagnostics.CodeAnalysis;
using Gachnang.Core.Common;
using Gachnang.Core.Entities;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Gachnang.Core.Contexts;

/// <summary>
///     Holds metadata for entity keys, indicating if it's an entity type and providing delegates for strongly typed
///     ID operations.
/// </summary>
public interface IEntityKeyMetadataEntry
{
    /// <summary>Indicates whether the current type implements <see cref="IEntity{TKey}" />.</summary>
    [MemberNotNullWhen(true, nameof(EntityKeyType))]
    bool IsEntityType { get; }

    /// <summary>Gets the type of the entity key.</summary>
    Type? EntityKeyType { get; }

    /// <summary>
    ///     Delegate for retrieving a strongly typed ID as a Guid from an object. It can be null if
    ///     <see cref="IEntity{TKey}.Id" /> is not a strongly typed Guid.
    /// </summary>
    Func<object, Guid>? StronglyTypedIdGetValueDelegate { get; }

    /// <summary>
    ///     Delegate for constructing a new strongly typed ID from a Guid. It can be null if
    ///     <see cref="IEntity{TKey}.Id" /> is not a strongly typed Guid.
    /// </summary>
    Func<Guid, object>? StronglyTypedIdConstructorDelegate { get; }

    /// <summary>Applies a unique identifier to an entity if it is of a specific type and the identifier is currently empty.</summary>
    /// <param name="entityEntry">
    ///     Represents the entity whose identifier is being applied or modified based on its current
    ///     state.
    /// </param>
    /// <param name="guidGenerator">Generates a new unique identifier when needed for the entity.</param>
    void ApplyEntityKey(EntityEntry entityEntry, IGuidGenerator guidGenerator);
}
