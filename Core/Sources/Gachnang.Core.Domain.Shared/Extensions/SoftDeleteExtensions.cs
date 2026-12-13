using System.Runtime.CompilerServices;
using Gachnang.Core.Entities;

namespace Gachnang.Core.Extensions;

/// <summary>Extensions for <see cref="ISoftDelete" />.</summary>
public static class SoftDeleteExtensions
{
    /// <summary>Sets the values of the entity as not deleted.</summary>
    /// <param name="entity">The entity to undelete.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Undelete(this ISoftDelete entity)
    {
        entity.IsDeleted = false;
    }

    /// <summary>Sets the values of the entity as not deleted.</summary>
    /// <param name="entity">The entity to undelete.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Undelete(this IHasDeleter entity)
    {
        entity.IsDeleted = false;
        entity.DeleterId = null;
    }

    /// <summary>Sets the values of the entity as not deleted.</summary>
    /// <param name="entity">The entity to undelete.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Undelete(this IHasDeletionTime entity)
    {
        entity.IsDeleted = false;
        entity.DeletionTime = null;
    }

    /// <summary>Sets the values of the entity as not deleted.</summary>
    /// <param name="entity">The entity to undelete.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Undelete(this IHasDeletionTimeAndDeleter entity)
    {
        entity.IsDeleted = false;
        entity.DeleterId = null;
        entity.DeletionTime = null;
    }
}
