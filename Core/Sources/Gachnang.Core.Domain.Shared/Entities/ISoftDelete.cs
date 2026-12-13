namespace Gachnang.Core.Entities;

/// <summary>
///     Represents entity that can be softly deleted.
///     <para>
///         Soft-delete entities are not actually deleted, but marked with <see cref="IsDeleted" /> =
///         <see langword="true" /> in the database. It is easier for the database to handle a boolean flag than actually
///         deleting date.
///     </para>
/// </summary>
public interface ISoftDelete
{
    /// <summary>Marks an Entity as 'Deleted' when set to <see langword="true" />.</summary>
    bool IsDeleted { get; set; }
}
