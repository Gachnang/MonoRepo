namespace Gachnang.Benchmarks.DynamicTrigger;

public class EntityEntry
{
    public EntityEntry(object entity, Type entityType)
    {
        Entity = entity;
        EntityType = entityType;
    }

    public object Entity { get; }

    public Type EntityType { get; }
}

public class EntityEntry<TEntity> : EntityEntry
    where TEntity : class
{
    public EntityEntry(TEntity entity) : base(entity, typeof(TEntity)) { }

    public new TEntity Entity => (TEntity)base.Entity;
}

/// <summary>Represents entity with concurrency check.</summary>
public interface IBenchmarkHasConcurrencyToken
{
    /// <summary>
    ///     Gets or sets ConcurrencyToken for concurrency check.
    ///     <para>
    ///         Optimistic concurrency checks are used to prevent two users from updating the same entity simultaneously.
    ///         Will be the last time (Ticks of UTC to not get influenced by timezone) this entity was created or updated so it
    ///         can also be used to detect changes.
    ///     </para>
    /// </summary>
    long ConcurrencyToken { get; set; }
}

/// <summary>Represents entity that have a creation time.</summary>
public interface IBenchmarkHasCreationTime
{
    /// <summary>Gets or sets creation time.</summary>
    DateTimeOffset CreationTime { get; set; }
}

/// <summary>
///     Represents entity that may have a deletion time. It also makes the class soft delete (see
///     <see cref="IBenchmarkSoftDelete" />).
/// </summary>
public interface IBenchmarkHasDeletionTime : IBenchmarkSoftDelete
{
    /// <summary>
    ///     Gets or sets the deletion time.
    ///     <para>
    ///         The value to determine if an entity is deleted or not is <see cref="IBenchmarkSoftDelete.IsDeleted" />.
    ///         <br /> This value is only for audit purposes and can be used to determine when an entity was deleted, however,
    ///         it does not have any effect on the deletion process and does not mean the entity is actually deleted when set.
    ///         <br /> Reason is performance optimization since checking for a <see langword="bool" /> is faster than checking
    ///         if a <see cref="DateTimeOffset" /> is before current dateTime.
    ///     </para>
    /// </summary>
    DateTimeOffset? DeletionTime { get; set; }
}

/// <summary>
///     Represents entity that can be softly deleted.
///     <para>
///         Soft-delete entities are not actually deleted, but marked with <see cref="IsDeleted" /> =
///         <see langword="true" /> in the database. It is easier for the database to handle a boolean flag than actually
///         deleting date.
///     </para>
/// </summary>
public interface IBenchmarkSoftDelete
{
    /// <summary>Marks an Entity as 'Deleted' when set to <see langword="true" />.</summary>
    bool IsDeleted { get; set; }
}

public sealed class BenchmarkEntityOne : IBenchmarkHasConcurrencyToken,
    IBenchmarkHasCreationTime,
    IBenchmarkHasDeletionTime
{
    public int Id { get; set; }
    public long ConcurrencyToken { get; set; }
    public DateTimeOffset CreationTime { get; set; }
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletionTime { get; set; }
}

public sealed class BenchmarkEntityTwo : IBenchmarkHasConcurrencyToken
{
    public Guid Id { get; set; }
    public long ConcurrencyToken { get; set; }
}

public sealed class BenchmarkEntityThree : IBenchmarkHasCreationTime, IBenchmarkSoftDelete
{
    public string Id { get; set; } = null!;
    public DateTimeOffset CreationTime { get; set; }
    public bool IsDeleted { get; set; }
}

public sealed class BenchmarkEntityFour : IBenchmarkSoftDelete
{
    public bool IsDeleted { get; set; }
}

public sealed class BenchmarkEntityFive;
